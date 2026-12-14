namespace Critiq.Analytics.Matomo.Models;

/// <summary>A website registered in Matomo.</summary>
public sealed record MatomoSite(int Id, string Name, string MainUrl, string TimeZone);

/// <summary>Headline numbers from VisitsSummary.get.</summary>
public sealed record VisitsSummary
{
    public long Visits { get; init; }
    public long? UniqueVisitors { get; init; }
    public long Actions { get; init; }
    public long Pageviews { get; init; }
    public double BounceRatePercent { get; init; }
    public double AvgSecondsOnSite { get; init; }
    public double ActionsPerVisit { get; init; }

    public static VisitsSummary Empty { get; } = new();
}

/// <summary>One point of a daily series.</summary>
public sealed record SeriesPoint(DateOnly Date, long Value);

/// <summary>A generic labelled row from a Matomo report (pages, channels, events, devices...).</summary>
public sealed record ReportRow(string Label, long Visits, long Count, string? Url = null);

/// <summary>Conversions for one Matomo goal in a period.</summary>
public sealed record GoalResult(int Id, string Name, long Conversions, double ConversionRatePercent, decimal Revenue);
