using Critiq.Analytics.Portal.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Sites;

public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<ClientSite> Sites { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct) =>
        Sites = await db.ClientSites.AsNoTracking().OrderBy(s => s.ClientName).ThenBy(s => s.Name).ToListAsync(ct);
}
