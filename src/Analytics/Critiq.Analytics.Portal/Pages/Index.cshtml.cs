using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Pages;

public sealed class IndexModel(
    PortalDbContext db,
    AnalyticsSnapshotService snapshots,
    LocalClock clock,
    ILogger<IndexModel> logger) : PageModel
{
    public static readonly (string Key, string Label)[] Periods =
    [
        ("today", "Today"),
        ("7d", "Last 7 days"),
        ("30d", "Last 30 days"),
        ("90d", "Last 90 days"),
        ("lastmonth", "Last month"),
        ("custom", "Custom"),
    ];

    [BindProperty(SupportsGet = true)]
    public int? Site { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Period { get; set; } = "30d";

    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    public IReadOnlyList<ClientSite> Sites { get; private set; } = [];

    public ClientSite? Current { get; private set; }

    public DateRange Range { get; private set; }

    public AnalyticsSnapshot? Snapshot { get; private set; }

    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Sites = await db.ClientSites.AsNoTracking().Where(s => s.Active).OrderBy(s => s.ClientName).ThenBy(s => s.Name).ToListAsync(ct);
        Current = Sites.FirstOrDefault(s => s.Id == Site) ?? Sites.FirstOrDefault();
        Range = ResolveRange(Period, From, To, clock.Today);
        From = Range.Start;
        To = Range.End;

        if (Current is null)
        {
            return;
        }

        try
        {
            Snapshot = await snapshots.GetAsync(Current.MatomoSiteId, Range, ct: ct);
        }
        catch (Exception ex) when (ex is MatomoApiException or HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Dashboard load failed for Matomo site {SiteId}", Current.MatomoSiteId);
            Error = ex is MatomoApiException ? ex.Message : "Matomo didn't respond. Check that it's online and that Matomo:BaseUrl is right.";
        }
    }

    internal static DateRange ResolveRange(string period, DateOnly? from, DateOnly? to, DateOnly today) => period switch
    {
        "today" => new DateRange(today, today),
        "7d" => DateRange.LastDaysIncludingToday(7, today),
        "90d" => DateRange.LastDaysIncludingToday(90, today),
        "lastmonth" => DateRange.PreviousMonth(today),
        "custom" when from is not null && to is not null && from <= to && to <= today => new DateRange(from.Value, to.Value),
        _ => DateRange.LastDaysIncludingToday(30, today),
    };
}
