namespace Critiq.Analytics.Matomo.Models;

/// <summary>
/// Everything shown on a dashboard or frozen into a client report for one site and period.
/// It is serialized to JSON when a report draft is created, so keep changes additive.
/// </summary>
public sealed record AnalyticsSnapshot
{
    public required int MatomoSiteId { get; init; }
    public required DateOnly Start { get; init; }
    public required DateOnly End { get; init; }
    public required DateTimeOffset RetrievedAt { get; init; }

    public required VisitsSummary Summary { get; init; }
    public required VisitsSummary PreviousSummary { get; init; }
    public IReadOnlyList<SeriesPoint> DailyVisits { get; init; } = [];
    public IReadOnlyList<ReportRow> TopPages { get; init; } = [];
    public IReadOnlyList<ReportRow> Channels { get; init; } = [];
    public IReadOnlyList<ReportRow> Referrers { get; init; } = [];
    public IReadOnlyList<ReportRow> EventCategories { get; init; } = [];
    public IReadOnlyList<ReportRow> EventActions { get; init; } = [];
    public IReadOnlyList<GoalResult> Goals { get; init; } = [];
    public IReadOnlyList<ReportRow> DeviceTypes { get; init; } = [];

    public DateRange Range => new(Start, End);

    /// <summary>Percent change from the previous period, or null when there is nothing to compare against.</summary>
    public static double? Change(double current, double previous) =>
        previous == 0 ? null : Math.Round((current - previous) / previous * 100, 1);
}
