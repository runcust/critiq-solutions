using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Matomo;

/// <summary>
/// Realistic, repeatable fake data for demos and local testing without a Matomo server.
/// Turn on with <c>Matomo:UseSampleData = true</c>. Never use in production.
/// </summary>
public sealed class SampleMatomoClient : IMatomoClient
{
    private static readonly MatomoSite[] Sites =
    [
        new(1, "baltimorecarnival.org (sample data)", "https://baltimorecarnival.org", "America/New_York"),
        new(2, "critiqsolutions.com (sample data)", "https://critiqsolutions.com", "America/New_York"),
    ];

    public Task<IReadOnlyList<MatomoSite>> GetSitesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MatomoSite>>(Sites);

    public async Task<VisitsSummary> GetVisitsSummaryAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        var visits = (await GetDailyVisitsAsync(siteId, range, ct)).Sum(p => p.Value);
        var rng = Rng(siteId, range.Start.DayNumber);
        return new VisitsSummary
        {
            Visits = visits,
            UniqueVisitors = (long)(visits * 0.78),
            Actions = (long)(visits * 3.1),
            Pageviews = (long)(visits * 2.7),
            BounceRatePercent = Math.Round(34 + (rng.NextDouble() * 14), 1),
            AvgSecondsOnSite = 95 + rng.Next(80),
            ActionsPerVisit = 3.1,
        };
    }

    public Task<IReadOnlyList<SeriesPoint>> GetDailyVisitsAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        var scale = siteId == 1 ? 1.0 : 0.35;
        var points = Enumerable.Range(0, range.Days).Select(i =>
        {
            var day = range.Start.AddDays(i);
            var rng = Rng(siteId, day.DayNumber);
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 1.35 : 1.0;
            var season = 1 + (0.6 * Math.Sin(day.DayOfYear / 365.0 * Math.PI)); // busier toward summer carnival season
            return new SeriesPoint(day, (long)(((110 * season * weekend) + rng.Next(40)) * scale));
        }).ToList();
        return Task.FromResult<IReadOnlyList<SeriesPoint>>(points);
    }

    public Task<IReadOnlyList<ReportRow>> GetTopPagesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        Rows(siteId, range, limit, ("/", 32), ("/tickets", 19), ("/schedule", 13), ("/vendors", 6.4), ("/events", 3.8), ("/parade-route", 3), ("/about", 2.2), ("/contact", 1.1));

    public Task<IReadOnlyList<ReportRow>> GetChannelsAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        Rows(siteId, range, 10, ("Direct Entry", 21), ("Social Networks", 17), ("Search Engines", 12), ("Websites", 3.2), ("Campaigns", 1.5));

    public Task<IReadOnlyList<ReportRow>> GetReferrersAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        Rows(siteId, range, limit, ("Facebook", 12), ("Google", 11), ("Instagram", 5), ("baltimoresun.com", 1.4), ("Bing", 0.9));

    public Task<IReadOnlyList<ReportRow>> GetEventCategoriesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        Rows(siteId, range, limit, ("Tickets", 8.2), ("Vendors", 2.1), ("Forms", 0.95));

    public Task<IReadOnlyList<ReportRow>> GetEventActionsAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        Rows(siteId, range, limit, ("Click", 9.8), ("Vendor application submitted", 0.6), ("Band registration submitted", 0.3), ("Sponsor inquiry submitted", 0.2));

    public Task<IReadOnlyList<ReportRow>> GetDeviceTypesAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        Rows(siteId, range, 10, ("Smartphone", 37), ("Desktop", 14), ("Tablet", 2.2));

    public async Task<IReadOnlyList<GoalResult>> GetGoalsAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        var visits = (await GetVisitsSummaryAsync(siteId, range, ct)).Visits;
        return
        [
            new GoalResult(1, "Ticket link click", (long)(visits * 0.12), 12.0, 0),
            new GoalResult(2, "Vendor interest click", (long)(visits * 0.035), 3.5, 0),
            new GoalResult(3, "Vendor application submitted", (long)(visits * 0.006), 0.6, 0),
            new GoalResult(4, "Sponsor inquiry submitted", (long)(visits * 0.002), 0.2, 0),
            new GoalResult(5, "Band registration submitted", (long)(visits * 0.003), 0.3, 0),
        ];
    }

    private Task<IReadOnlyList<ReportRow>> Rows(int siteId, DateRange range, int limit, params (string Label, double Weight)[] rows)
    {
        var total = GetDailyVisitsAsync(siteId, range).Result.Sum(p => p.Value) / 100.0;
        var rng = Rng(siteId, range.End.DayNumber);
        var result = rows
            .Select(r => (r.Label, Visits: (long)(r.Weight * total * (0.9 + (rng.NextDouble() * 0.2)))))
            .Select(r => new ReportRow(r.Label, r.Visits, (long)(r.Visits * 1.4)))
            .OrderByDescending(r => r.Count)
            .Take(limit)
            .ToList();
        return Task.FromResult<IReadOnlyList<ReportRow>>(result);
    }

#pragma warning disable CA5394 // Not security-sensitive: sample data only.
    private static Random Rng(int siteId, int seed) => new(HashCode.Combine(siteId, seed) & int.MaxValue);
#pragma warning restore CA5394
}
