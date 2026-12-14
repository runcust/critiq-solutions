using System.Globalization;

namespace Critiq.Analytics.Matomo.Models;

/// <summary>An inclusive range of calendar days in the site's time zone.</summary>
public readonly record struct DateRange
{
    public DateRange(DateOnly start, DateOnly end)
    {
        if (end < start)
        {
            throw new ArgumentException("End must be on or after start.", nameof(end));
        }

        Start = start;
        End = end;
    }

    public DateOnly Start { get; }

    public DateOnly End { get; }

    public int Days => End.DayNumber - Start.DayNumber + 1;

    /// <summary>The range of equal length immediately before this one, used for period-over-period change.</summary>
    public DateRange Previous() => new(Start.AddDays(-Days), Start.AddDays(-1));

    /// <summary>Matomo's <c>date</c> parameter for <c>period=range</c> or <c>period=day</c>.</summary>
    public string ToMatomoDate() =>
        string.Create(CultureInfo.InvariantCulture, $"{Start:yyyy-MM-dd},{End:yyyy-MM-dd}");

    /// <summary>The last <paramref name="days"/> complete days, ending yesterday.</summary>
    public static DateRange LastDays(int days, DateOnly today) => new(today.AddDays(-days), today.AddDays(-1));

    /// <summary>The last <paramref name="days"/> days including today, so live visits show up straight away.</summary>
    public static DateRange LastDaysIncludingToday(int days, DateOnly today) => new(today.AddDays(1 - days), today);

    /// <summary>The previous full calendar month.</summary>
    public static DateRange PreviousMonth(DateOnly today)
    {
        var firstOfThisMonth = new DateOnly(today.Year, today.Month, 1);
        var firstOfLast = firstOfThisMonth.AddMonths(-1);
        return new(firstOfLast, firstOfThisMonth.AddDays(-1));
    }

    public override string ToString() =>
        Start.Year == End.Year
            ? string.Create(CultureInfo.InvariantCulture, $"{Start:MMM d} – {End:MMM d, yyyy}")
            : string.Create(CultureInfo.InvariantCulture, $"{Start:MMM d, yyyy} – {End:MMM d, yyyy}");
}
