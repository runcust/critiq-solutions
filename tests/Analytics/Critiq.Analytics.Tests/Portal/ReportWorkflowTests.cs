using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Tests.Portal;

public sealed class ReportWorkflowTests : IDisposable
{
    private static readonly DateRange November = new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
    private static readonly Actor Analyst = new("analyst@critiq.test", IsAdmin: false);
    private static readonly Actor Admin = new("admin@critiq.test", IsAdmin: true);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly PortalDbContext _db;
    private readonly CapturingEmailSender _email = new();
    private readonly PortalOptions _options = new() { ClientSendBcc = "analytics@critiq.test" };
    private readonly ReportWorkflowService _workflow;
    private readonly int _siteId;

    public ReportWorkflowTests()
    {
        _connection.Open();
        _db = new PortalDbContext(new DbContextOptionsBuilder<PortalDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _options.InternalRecipients.Add("team@critiq.test");

        var site = new ClientSite
        {
            ClientName = "Baltimore Carnival",
            Name = "baltimorecarnival.org",
            Url = "https://baltimorecarnival.org",
            MatomoSiteId = 1,
            ReportRecipients = "director@carnival.test; marketing@carnival.test",
        };
        _db.ClientSites.Add(site);
        _db.SaveChanges();
        _siteId = site.Id;

        var matomoOptions = Options.Create(new MatomoOptions { TokenAuth = "x", CacheMinutes = 0 });
        var snapshots = new AnalyticsSnapshotService(new FakeMatomo(), new MemoryCache(new MemoryCacheOptions()), matomoOptions, TimeProvider.System);
        _workflow = new ReportWorkflowService(_db, snapshots, _email, Options.Create(_options), TimeProvider.System, NullLogger<ReportWorkflowService>.Instance);
    }

    [Fact]
    public async Task Draft_freezes_a_snapshot_and_names_the_month()
    {
        var report = await _workflow.CreateDraftAsync(_siteId, November, Analyst);

        Assert.Equal(ReportStatus.Draft, report.Status);
        Assert.Equal("baltimorecarnival.org website report: November 2026", report.Title);
        var snapshot = SnapshotSerializer.Deserialize(report.SnapshotJson);
        Assert.NotNull(snapshot);
        Assert.Equal(1000, snapshot.Summary.Visits);
        Assert.Equal(30, snapshot.DailyVisits.Count);
    }

    [Fact]
    public async Task Duplicate_period_is_rejected()
    {
        await _workflow.CreateDraftAsync(_siteId, November, Analyst);
        await Assert.ThrowsAsync<WorkflowException>(() => _workflow.CreateDraftAsync(_siteId, November, Analyst));
    }

    [Fact]
    public async Task Full_happy_path_sends_to_client_recipients_only_after_approval()
    {
        var report = await _workflow.CreateDraftAsync(_siteId, November, Analyst);
        await _workflow.UpdateNarrativeAsync(report.Id, report.Title, "Strong month.", "- Ticket clicks up", null, "secret internal note", Analyst);

        await Assert.ThrowsAsync<WorkflowException>(() => _workflow.SendToClientAsync(report.Id, Admin));

        await _workflow.SubmitForReviewAsync(report.Id, Analyst);
        Assert.Contains(_email.Sent, m => m.To.Contains("team@critiq.test") && m.Subject.Contains("Ready for review", StringComparison.Ordinal));

        await Assert.ThrowsAsync<WorkflowException>(() => _workflow.ApproveAsync(report.Id, Analyst));
        await _workflow.ApproveAsync(report.Id, Admin);
        await _workflow.SendToClientAsync(report.Id, Admin);

        var clientEmail = _email.Sent.Last();
        Assert.Equal(["director@carnival.test", "marketing@carnival.test"], clientEmail.To);
        Assert.Equal(["analytics@critiq.test"], clientEmail.Bcc);
        Assert.DoesNotContain("secret internal note", clientEmail.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain("secret internal note", clientEmail.TextBody, StringComparison.Ordinal);

        var saved = await _db.Reports.Include(r => r.Activity).SingleAsync(r => r.Id == report.Id);
        Assert.Equal(ReportStatus.Sent, saved.Status);
        Assert.NotNull(saved.SentAt);
        Assert.Contains(saved.Activity, a => a.Action == "Sent to client");
    }

    [Fact]
    public async Task Submit_requires_a_summary()
    {
        var report = await _workflow.CreateDraftAsync(_siteId, November, Analyst);
        await Assert.ThrowsAsync<WorkflowException>(() => _workflow.SubmitForReviewAsync(report.Id, Analyst));
    }

    [Fact]
    public async Task Second_approver_rule_blocks_self_approval()
    {
        _options.RequireSecondApprover = true;
        var report = await _workflow.CreateDraftAsync(_siteId, November, Admin);
        await _workflow.UpdateNarrativeAsync(report.Id, report.Title, "Summary", null, null, null, Admin);
        await _workflow.SubmitForReviewAsync(report.Id, Admin);

        await Assert.ThrowsAsync<WorkflowException>(() => _workflow.ApproveAsync(report.Id, Admin));
        await _workflow.ApproveAsync(report.Id, new Actor("other-admin@critiq.test", IsAdmin: true));
    }

    [Fact]
    public async Task Approved_report_is_locked_until_returned_to_draft()
    {
        var report = await _workflow.CreateDraftAsync(_siteId, November, Analyst);
        await _workflow.UpdateNarrativeAsync(report.Id, report.Title, "Summary", null, null, null, Analyst);
        await _workflow.SubmitForReviewAsync(report.Id, Analyst);
        await _workflow.ApproveAsync(report.Id, Admin);

        await Assert.ThrowsAsync<WorkflowException>(() =>
            _workflow.UpdateNarrativeAsync(report.Id, "New", "Changed", null, null, null, Analyst));

        await _workflow.ReturnToDraftAsync(report.Id, "Fix the ticket numbers", Admin);
        await _workflow.UpdateNarrativeAsync(report.Id, "New", "Changed", null, null, null, Analyst);
        Assert.Equal("Changed", (await _db.Reports.AsNoTracking().SingleAsync(r => r.Id == report.Id)).Summary);
    }

    [Fact]
    public async Task Monthly_drafts_are_created_once_per_site()
    {
        var today = new DateOnly(2026, 12, 1);
        Assert.Equal(1, await _workflow.CreateMonthlyDraftsAsync(today));
        Assert.Equal(0, await _workflow.CreateMonthlyDraftsAsync(today));
        var report = await _db.Reports.SingleAsync();
        Assert.Equal(November.Start, report.PeriodStart);
        Assert.Contains(_email.Sent, m => m.Subject.Contains("New draft", StringComparison.Ordinal));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
