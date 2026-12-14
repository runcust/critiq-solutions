using System.ComponentModel.DataAnnotations;
using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Reports;

public sealed class EditModel(PortalDbContext db, ReportWorkflowService workflow, ILogger<EditModel> logger) : PageModel
{
    public ClientReport Report { get; private set; } = null!;

    public AnalyticsSnapshot? Snapshot { get; private set; }

    [BindProperty]
    public NarrativeInput Input { get; set; } = new();

    [BindProperty]
    public string? Comment { get; set; }

    public sealed class NarrativeInput
    {
        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(4000), Display(Name = "Executive summary")]
        public string? Summary { get; set; }

        [StringLength(4000)]
        public string? Highlights { get; set; }

        [StringLength(4000)]
        public string? Recommendations { get; set; }

        [StringLength(4000), Display(Name = "Internal notes")]
        public string? InternalNotes { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (!await LoadAsync(id, ct))
        {
            return NotFound();
        }

        Input = new NarrativeInput
        {
            Title = Report.Title,
            Summary = Report.Summary,
            Highlights = Report.Highlights,
            Recommendations = Report.Recommendations,
            InternalNotes = Report.InternalNotes,
        };
        return Page();
    }

    public Task<IActionResult> OnPostSaveAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: true, "Saved.", _ => Task.CompletedTask, ct);

    public Task<IActionResult> OnPostSubmitAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: true, "Submitted for review. The Critiq team has been notified.", a => workflow.SubmitForReviewAsync(id, a, ct), ct);

    public Task<IActionResult> OnPostApproveAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: true, "Approved. Check the preview, then send it to the client.", a => workflow.ApproveAsync(id, a, ct), ct);

    public Task<IActionResult> OnPostReturnAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: false, "Returned to draft.", a => workflow.ReturnToDraftAsync(id, Comment, a, ct), ct);

    public Task<IActionResult> OnPostRefreshAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: true, "Numbers refreshed from Matomo.", a => workflow.RefreshDataAsync(id, a, ct), ct);

    public Task<IActionResult> OnPostSendAsync(int id, CancellationToken ct) =>
        RunAsync(id, saveFirst: false, "Sent to the client.", a => workflow.SendToClientAsync(id, a, ct), ct);

    private async Task<IActionResult> RunAsync(int id, bool saveFirst, string success, Func<Actor, Task> action, CancellationToken ct)
    {
        if (!await LoadAsync(id, ct))
        {
            return NotFound();
        }

        var actor = User.ToActor();
        try
        {
            if (saveFirst && ReportWorkflowService.CanEdit(Report.Status))
            {
                if (!ModelState.IsValid)
                {
                    return Page();
                }

                await workflow.UpdateNarrativeAsync(id, Input.Title, Input.Summary, Input.Highlights, Input.Recommendations, Input.InternalNotes, actor, ct);
            }

            await action(actor);
            TempData["Message"] = success;
        }
        catch (Exception ex) when (ex is WorkflowException or MatomoApiException)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or MailKit.ServiceNotConnectedException or MailKit.Net.Smtp.SmtpCommandException or MailKit.Security.AuthenticationException or System.Net.Sockets.SocketException)
        {
            logger.LogError(ex, "Report action failed for report {ReportId}", id);
            TempData["Error"] = "That didn't go through because an outside service (Matomo or the mail server) failed. Nothing was sent. Try again shortly.";
        }

        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id, CancellationToken ct)
    {
        var report = await db.Reports.AsNoTracking()
            .Include(r => r.ClientSite)
            .Include(r => r.Activity)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null)
        {
            return false;
        }

        Report = report;
        Snapshot = SnapshotSerializer.Deserialize(report.SnapshotJson);
        return true;
    }
}
