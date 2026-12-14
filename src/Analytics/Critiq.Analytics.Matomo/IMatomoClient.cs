using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Matomo;

/// <summary>Read-only access to the Matomo Reporting API.</summary>
public interface IMatomoClient
{
    Task<IReadOnlyList<MatomoSite>> GetSitesAsync(CancellationToken ct = default);

    Task<VisitsSummary> GetVisitsSummaryAsync(int siteId, DateRange range, CancellationToken ct = default);

    Task<IReadOnlyList<SeriesPoint>> GetDailyVisitsAsync(int siteId, DateRange range, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetTopPagesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetChannelsAsync(int siteId, DateRange range, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetReferrersAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetEventCategoriesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetEventActionsAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default);

    Task<IReadOnlyList<GoalResult>> GetGoalsAsync(int siteId, DateRange range, CancellationToken ct = default);

    Task<IReadOnlyList<ReportRow>> GetDeviceTypesAsync(int siteId, DateRange range, CancellationToken ct = default);
}
