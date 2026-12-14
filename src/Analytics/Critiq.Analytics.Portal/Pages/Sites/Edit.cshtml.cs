using System.Net.Mail;
using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages.Sites;

[Authorize(Roles = Roles.Admin)]
public sealed class EditModel(PortalDbContext db, IMatomoClient matomo, TimeProvider time, ILogger<EditModel> logger) : PageModel
{
    [BindProperty]
    public ClientSite Site { get; set; } = new();

    public IReadOnlyList<MatomoSite> MatomoSites { get; private set; } = [];

    public string? MatomoError { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken ct)
    {
        if (id is not null)
        {
            var site = await db.ClientSites.FindAsync([id.Value], ct);
            if (site is null)
            {
                return NotFound();
            }

            Site = site;
        }

        await LoadMatomoSitesAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        foreach (var address in Site.RecipientList())
        {
            if (!MailAddress.TryCreate(address, out _))
            {
                ModelState.AddModelError("Site.ReportRecipients", $"'{address}' isn't a valid email address.");
            }
        }

        if (await db.ClientSites.AnyAsync(s => s.MatomoSiteId == Site.MatomoSiteId && s.Id != Site.Id, ct))
        {
            ModelState.AddModelError("Site.MatomoSiteId", "Another client site already uses this Matomo site ID.");
        }

        if (!ModelState.IsValid)
        {
            await LoadMatomoSitesAsync(ct);
            return Page();
        }

        Site.ReportRecipients = string.Join(", ", Site.RecipientList());
        if (Site.Id == 0)
        {
            Site.CreatedAt = time.GetUtcNow();
            db.ClientSites.Add(Site);
        }
        else
        {
            db.ClientSites.Update(Site);
        }

        await db.SaveChangesAsync(ct);
        TempData["Message"] = $"Saved {Site.Name}.";
        return RedirectToPage("Index");
    }

    private async Task LoadMatomoSitesAsync(CancellationToken ct)
    {
        try
        {
            MatomoSites = await matomo.GetSitesAsync(ct);
        }
        catch (Exception ex) when (ex is MatomoApiException or HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Could not list Matomo sites");
            MatomoError = "Couldn't list sites from Matomo, so enter the site ID by hand.";
        }
    }
}
