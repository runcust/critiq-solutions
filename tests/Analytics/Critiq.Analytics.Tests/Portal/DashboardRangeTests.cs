using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Pages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Tests.Portal;

public sealed class DashboardRangeTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("today", "2026-12-14", "2026-12-14")]
    [InlineData("7d", "2026-12-08", "2026-12-14")]
    [InlineData("30d", "2026-11-15", "2026-12-14")]
    [InlineData("unknown", "2026-11-15", "2026-12-14")]
    [InlineData("lastmonth", "2026-11-01", "2026-11-30")]
    public void Presets_include_today_except_last_month(string period, string start, string end)
    {
        var range = IndexModel.ResolveRange(period, null, null, Today);
        Assert.Equal(DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture), range.Start);
        Assert.Equal(DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture), range.End);
    }

    [Fact]
    public void Live_ranges_are_cached_briefly_and_closed_ranges_keep_the_configured_time()
    {
        var service = new AnalyticsSnapshotService(
            new FakeMatomo(),
            new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new MatomoOptions { TokenAuth = "x", CacheMinutes = 10 }),
            new FixedTime(new DateTimeOffset(2026, 12, 14, 18, 0, 0, TimeSpan.Zero)));

        Assert.Equal(TimeSpan.FromMinutes(1), service.CacheDuration(new DateRange(new DateOnly(2026, 12, 8), Today)));
        Assert.Equal(TimeSpan.FromMinutes(10), service.CacheDuration(new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30))));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
