using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Reports;

public sealed class NewModel(PortalDbContext db, ReportWorkflowService workflow, LocalClock clock, ILogger<NewModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Site { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    public IReadOnlyList<ClientSite> Sites { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        await LoadSitesAsync(ct);
        var lastMonth = DateRange.PreviousMonth(clock.Today);
        From ??= lastMonth.Start;
        To ??= lastMonth.End;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (Site is null || From is null || To is null || From > To || To >= clock.Today)
        {
            ModelState.AddModelError(string.Empty, "Choose a site and a period that ends before today.");
        }

        if (!ModelState.IsValid)
        {
            await LoadSitesAsync(ct);
            return Page();
        }

        try
        {
            var report = await workflow.CreateDraftAsync(Site!.Value, new DateRange(From!.Value, To!.Value), User.ToActor(), ct);
            TempData["Message"] = "Draft created with the latest numbers from Matomo. Add your analysis, then submit it for review.";
            return RedirectToPage("Edit", new { id = report.Id });
        }
        catch (Exception ex) when (ex is WorkflowException or MatomoApiException or HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Could not create report draft");
            ModelState.AddModelError(string.Empty, ex is WorkflowException or MatomoApiException ? ex.Message : "Matomo didn't respond. Try again shortly.");
            await LoadSitesAsync(ct);
            return Page();
        }
    }

    private async Task LoadSitesAsync(CancellationToken ct) =>
        Sites = await db.ClientSites.AsNoTracking().Where(s => s.Active).OrderBy(s => s.ClientName).ThenBy(s => s.Name).ToListAsync(ct);
}
