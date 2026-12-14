using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Reports;

public sealed class PreviewModel(PortalDbContext db) : PageModel
{
    public ClientReport Report { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var report = await db.Reports.AsNoTracking().Include(r => r.ClientSite).FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null)
        {
            return NotFound();
        }

        Report = report;
        return Page();
    }

    /// <summary>The exact HTML the client will receive, shown in an iframe on the preview page.</summary>
    public async Task<IActionResult> OnGetEmailAsync(int id, CancellationToken ct)
    {
        var report = await db.Reports.AsNoTracking().Include(r => r.ClientSite).FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null)
        {
            return NotFound();
        }

        var html = ReportEmailRenderer.RenderHtml(report, SnapshotSerializer.Deserialize(report.SnapshotJson));
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; img-src data: https:";
        return Content(html, "text/html");
    }
}
