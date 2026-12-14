using Critiq.Analytics.Matomo.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Matomo;

/// <summary>Builds a complete <see cref="AnalyticsSnapshot"/> for a site and period, with short-lived caching.</summary>
public sealed class AnalyticsSnapshotService(
    IMatomoClient matomo,
    IMemoryCache cache,
    IOptions<MatomoOptions> options,
    TimeProvider time)
{
    private readonly MatomoOptions _options = options.Value;

    public async Task<AnalyticsSnapshot> GetAsync(int siteId, DateRange range, bool bypassCache = false, CancellationToken ct = default)
    {
        var key = $"matomo:snapshot:{siteId}:{range.ToMatomoDate()}";
        if (!bypassCache && _options.CacheMinutes > 0 && cache.TryGetValue(key, out AnalyticsSnapshot? cached) && cached is not null)
        {
            return cached;
        }

        var summary = matomo.GetVisitsSummaryAsync(siteId, range, ct);
        var previous = matomo.GetVisitsSummaryAsync(siteId, range.Previous(), ct);
        var daily = matomo.GetDailyVisitsAsync(siteId, range, ct);
        var pages = matomo.GetTopPagesAsync(siteId, range, 10, ct);
        var channels = matomo.GetChannelsAsync(siteId, range, ct);
        var referrers = matomo.GetReferrersAsync(siteId, range, 10, ct);
        var categories = matomo.GetEventCategoriesAsync(siteId, range, 10, ct);
        var actions = matomo.GetEventActionsAsync(siteId, range, 10, ct);
        var goals = matomo.GetGoalsAsync(siteId, range, ct);
        var devices = matomo.GetDeviceTypesAsync(siteId, range, ct);

        await Task.WhenAll(summary, previous, daily, pages, channels, referrers, categories, actions, goals, devices);

        var snapshot = new AnalyticsSnapshot
        {
            MatomoSiteId = siteId,
            Start = range.Start,
            End = range.End,
            RetrievedAt = time.GetUtcNow(),
            Summary = await summary,
            PreviousSummary = await previous,
            DailyVisits = await daily,
            TopPages = await pages,
            Channels = await channels,
            Referrers = await referrers,
            EventCategories = await categories,
            EventActions = await actions,
            Goals = await goals,
            DeviceTypes = await devices,
        };

        if (_options.CacheMinutes > 0)
        {
            cache.Set(key, snapshot, CacheDuration(range));
        }

        return snapshot;
    }

    /// <summary>
    /// Ranges that reach today (in any time zone) change minute by minute, so they're cached for at most a minute.
    /// Closed ranges keep the configured cache time.
    /// </summary>
    internal TimeSpan CacheDuration(DateRange range)
    {
        var configured = TimeSpan.FromMinutes(_options.CacheMinutes);
        var earliestPossibleToday = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime.AddDays(-1));
        return range.End >= earliestPossibleToday && configured > LiveCacheDuration ? LiveCacheDuration : configured;
    }

    private static readonly TimeSpan LiveCacheDuration = TimeSpan.FromMinutes(1);
}
