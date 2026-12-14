using System.Globalization;
using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Critiq.Shared.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Portal.Services;

/// <summary>Thrown when a report action is not allowed in the report's current state or for the current user.</summary>
public sealed class WorkflowException(string message) : Exception(message);

/// <summary>Who is acting on a report.</summary>
public sealed record Actor(string Name, bool IsAdmin);

/// <summary>
/// The review workflow for client reports:
/// Draft → (submit) → InReview → (approve, admin only) → Approved → (send) → Sent.
/// A report in review or approved can be returned to Draft with a comment.
/// </summary>
public sealed class ReportWorkflowService(
    PortalDbContext db,
    AnalyticsSnapshotService snapshots,
    IEmailSender email,
    IOptions<PortalOptions> options,
    TimeProvider time,
    ILogger<ReportWorkflowService> logger)
{
    private readonly PortalOptions _options = options.Value;

    public static bool CanEdit(ReportStatus status) => status is ReportStatus.Draft or ReportStatus.InReview;

    public static bool CanSubmit(ReportStatus status) => status == ReportStatus.Draft;

    public static bool CanApprove(ReportStatus status) => status == ReportStatus.InReview;

    public static bool CanReturn(ReportStatus status) => status is ReportStatus.InReview or ReportStatus.Approved;

    public static bool CanSend(ReportStatus status) => status == ReportStatus.Approved;

    public static string DefaultTitle(ClientSite site, DateRange range)
    {
        var isWholeMonth = range.Start.Day == 1 && range.End == range.Start.AddMonths(1).AddDays(-1);
        var period = isWholeMonth
            ? range.Start.ToString("MMMM yyyy", CultureInfo.InvariantCulture)
            : range.ToString();
        return $"{site.Name} website report: {period}";
    }

    public async Task<ClientReport> CreateDraftAsync(int clientSiteId, DateRange range, Actor actor, CancellationToken ct = default)
    {
        var site = await db.ClientSites.FindAsync([clientSiteId], ct)
            ?? throw new WorkflowException("That client site no longer exists.");

        var existing = await db.Reports.FirstOrDefaultAsync(
            r => r.ClientSiteId == clientSiteId && r.PeriodStart == range.Start && r.PeriodEnd == range.End, ct);
        if (existing is not null)
        {
            throw new WorkflowException($"A report for {site.Name} covering {range} already exists (#{existing.Id}).");
        }

        var snapshot = await snapshots.GetAsync(site.MatomoSiteId, range, bypassCache: true, ct);
        var now = time.GetUtcNow();
        var report = new ClientReport
        {
            ClientSiteId = site.Id,
            ClientSite = site,
            PeriodStart = range.Start,
            PeriodEnd = range.End,
            Status = ReportStatus.Draft,
            Title = DefaultTitle(site, range),
            SnapshotJson = SnapshotSerializer.Serialize(snapshot),
            CreatedBy = actor.Name,
            CreatedAt = now,
        };
        report.Activity.Add(Activity(actor, "Created draft"));
        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);
        return report;
    }

    public async Task RefreshDataAsync(int reportId, Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(report.Status == ReportStatus.Draft, "Numbers can only be refreshed while the report is a draft.");
        var snapshot = await snapshots.GetAsync(report.ClientSite!.MatomoSiteId, new DateRange(report.PeriodStart, report.PeriodEnd), bypassCache: true, ct);
        report.SnapshotJson = SnapshotSerializer.Serialize(snapshot);
        Touch(report, actor, "Refreshed numbers from Matomo");
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateNarrativeAsync(
        int reportId, string title, string? summary, string? highlights, string? recommendations, string? internalNotes,
        Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(CanEdit(report.Status), "Approved or sent reports can't be edited. Return it to draft first.");
        var changed = report.Title != title.Trim()
            || report.Summary != Clean(summary)
            || report.Highlights != Clean(highlights)
            || report.Recommendations != Clean(recommendations)
            || report.InternalNotes != Clean(internalNotes);
        if (!changed)
        {
            return;
        }

        report.Title = title.Trim();
        report.Summary = Clean(summary);
        report.Highlights = Clean(highlights);
        report.Recommendations = Clean(recommendations);
        report.InternalNotes = Clean(internalNotes);
        Touch(report, actor, "Edited");
        await db.SaveChangesAsync(ct);
    }

    public async Task SubmitForReviewAsync(int reportId, Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(CanSubmit(report.Status), "Only drafts can be submitted for review.");
        Require(!string.IsNullOrWhiteSpace(report.Summary), "Write an executive summary before submitting for review.");
        report.Status = ReportStatus.InReview;
        Touch(report, actor, "Submitted for review");
        await db.SaveChangesAsync(ct);
        await NotifyInternalAsync(report, $"Ready for review: {report.Title}", $"{actor.Name} submitted this report for review.", ct);
    }

    public async Task ApproveAsync(int reportId, Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(CanApprove(report.Status), "Only reports in review can be approved.");
        Require(actor.IsAdmin, "Only an admin can approve a report.");
        Require(!_options.RequireSecondApprover || !string.Equals(report.CreatedBy, actor.Name, StringComparison.OrdinalIgnoreCase),
            "A second person must approve this report.");
        report.Status = ReportStatus.Approved;
        report.ApprovedBy = actor.Name;
        report.ApprovedAt = time.GetUtcNow();
        Touch(report, actor, "Approved");
        await db.SaveChangesAsync(ct);
    }

    public async Task ReturnToDraftAsync(int reportId, string? comment, Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(CanReturn(report.Status), "Only reports in review or approved can be returned to draft.");
        report.Status = ReportStatus.Draft;
        report.ApprovedBy = null;
        report.ApprovedAt = null;
        Touch(report, actor, "Returned to draft", Clean(comment));
        await db.SaveChangesAsync(ct);
    }

    public async Task SendToClientAsync(int reportId, Actor actor, CancellationToken ct = default)
    {
        var report = await LoadAsync(reportId, ct);
        Require(CanSend(report.Status), "Only approved reports can be sent.");
        var recipients = report.ClientSite!.RecipientList();
        Require(recipients.Count > 0, $"Add client report recipients to {report.ClientSite.Name} first.");

        var snapshot = SnapshotSerializer.Deserialize(report.SnapshotJson);
        await email.SendAsync(new EmailMessage
        {
            To = recipients,
            Bcc = string.IsNullOrWhiteSpace(_options.ClientSendBcc) ? [] : [_options.ClientSendBcc],
            ReplyTo = _options.ClientReplyTo,
            Subject = ReportEmailRenderer.Subject(report),
            HtmlBody = ReportEmailRenderer.RenderHtml(report, snapshot),
            TextBody = ReportEmailRenderer.RenderText(report, snapshot),
        }, ct);

        report.Status = ReportStatus.Sent;
        report.SentAt = time.GetUtcNow();
        report.SentTo = string.Join(", ", recipients);
        Touch(report, actor, "Sent to client", report.SentTo);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Creates last month's draft for every active site that wants one. Safe to run repeatedly.</summary>
    public async Task<int> CreateMonthlyDraftsAsync(DateOnly today, CancellationToken ct = default)
    {
        var range = DateRange.PreviousMonth(today);
        var sites = await db.ClientSites
            .Where(s => s.Active && s.AutoMonthlyDraft)
            .Where(s => !s.Reports.Any(r => r.PeriodStart == range.Start && r.PeriodEnd == range.End))
            .ToListAsync(ct);

        var created = 0;
        foreach (var site in sites)
        {
            try
            {
                var report = await CreateDraftAsync(site.Id, range, new Actor("Monthly schedule", IsAdmin: false), ct);
                created++;
                await NotifyInternalAsync(report, $"New draft: {report.Title}",
                    "The monthly draft is ready. Review the numbers, write the summary and recommendations, then submit it for review.", ct);
            }
            catch (Exception ex) when (ex is MatomoApiException or HttpRequestException or TaskCanceledException or WorkflowException)
            {
                logger.LogError(ex, "Could not create the monthly draft for {Site}", site.Name);
            }
        }

        return created;
    }

    private async Task NotifyInternalAsync(ClientReport report, string subject, string message, CancellationToken ct)
    {
        if (_options.InternalRecipients.Count == 0)
        {
            return;
        }

        var link = $"{_options.BaseUrl.TrimEnd('/')}/Reports/Edit/{report.Id}";
        var encoder = System.Text.Encodings.Web.HtmlEncoder.Default;
        try
        {
            await email.SendAsync(new EmailMessage
            {
                To = _options.InternalRecipients.ToList(),
                Subject = $"[Critiq Insights] {subject}",
                TextBody = $"{message}\n\n{link}",
                HtmlBody = $"<p>{encoder.Encode(message)}</p><p><a href=\"{encoder.Encode(link)}\">Open the report in Critiq Insights</a></p>",
            }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed notification must not undo the workflow step that already succeeded.
            logger.LogError(ex, "Could not send internal notification for report {ReportId}", report.Id);
        }
    }

    private async Task<ClientReport> LoadAsync(int reportId, CancellationToken ct) =>
        await db.Reports.Include(r => r.ClientSite).FirstOrDefaultAsync(r => r.Id == reportId, ct)
        ?? throw new WorkflowException("That report no longer exists.");

    private void Touch(ClientReport report, Actor actor, string action, string? comment = null)
    {
        report.UpdatedBy = actor.Name;
        report.UpdatedAt = time.GetUtcNow();
        report.Activity.Add(Activity(actor, action, comment));
    }

    private ReportActivity Activity(Actor actor, string action, string? comment = null) =>
        new() { At = time.GetUtcNow(), User = actor.Name, Action = action, Comment = comment };

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new WorkflowException(message);
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
