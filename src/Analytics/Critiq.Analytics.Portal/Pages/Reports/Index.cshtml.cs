using Critiq.Analytics.Portal.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Reports;

public sealed class IndexModel(PortalDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public ReportStatus? Status { get; set; }

    public IReadOnlyList<ClientReport> Reports { get; private set; } = [];

    public IReadOnlyDictionary<ReportStatus, int> Counts { get; private set; } = new Dictionary<ReportStatus, int>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        Counts = await db.Reports.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        var query = db.Reports.AsNoTracking().Include(r => r.ClientSite).AsQueryable();
        if (Status is not null)
        {
            query = query.Where(r => r.Status == Status);
        }

        Reports = await query.OrderByDescending(r => r.PeriodEnd).ThenByDescending(r => r.Id).Take(200).ToListAsync(ct);
    }
}
