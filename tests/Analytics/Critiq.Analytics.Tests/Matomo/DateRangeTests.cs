using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Tests.Matomo;

public class DateRangeTests
{
    [Fact]
    public void Previous_is_same_length_and_adjacent()
    {
        var range = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var previous = range.Previous();
        Assert.Equal(new DateOnly(2026, 10, 2), previous.Start);
        Assert.Equal(new DateOnly(2026, 10, 31), previous.End);
        Assert.Equal(range.Days, previous.Days);
    }

    [Fact]
    public void PreviousMonth_handles_january()
    {
        var range = DateRange.PreviousMonth(new DateOnly(2027, 1, 15));
        Assert.Equal(new DateOnly(2026, 12, 1), range.Start);
        Assert.Equal(new DateOnly(2026, 12, 31), range.End);
    }

    [Fact]
    public void LastDays_ends_yesterday()
    {
        var range = DateRange.LastDays(7, new DateOnly(2026, 12, 14));
        Assert.Equal(new DateOnly(2026, 12, 7), range.Start);
        Assert.Equal(new DateOnly(2026, 12, 13), range.End);
        Assert.Equal("2026-12-07,2026-12-13", range.ToMatomoDate());
    }

    [Fact]
    public void LastDaysIncludingToday_ends_today()
    {
        var range = DateRange.LastDaysIncludingToday(7, new DateOnly(2026, 12, 14));
        Assert.Equal(new DateOnly(2026, 12, 8), range.Start);
        Assert.Equal(new DateOnly(2026, 12, 14), range.End);
        Assert.Equal(7, range.Days);
    }

    [Fact]
    public void End_before_start_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new DateRange(new DateOnly(2026, 1, 2), new DateOnly(2026, 1, 1)));
    }
}

public class SampleDataTests
{
    [Fact]
    public async Task Sample_client_is_repeatable_and_fills_every_day()
    {
        var client = new Critiq.Analytics.Matomo.SampleMatomoClient();
        var range = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        var first = await client.GetVisitsSummaryAsync(1, range);
        var second = await client.GetVisitsSummaryAsync(1, range);
        var series = await client.GetDailyVisitsAsync(1, range);

        Assert.Equal(first, second);
        Assert.Equal(30, series.Count);
        Assert.Equal(series.Sum(p => p.Value), first.Visits);
        Assert.NotEmpty(await client.GetGoalsAsync(1, range));
    }
}
