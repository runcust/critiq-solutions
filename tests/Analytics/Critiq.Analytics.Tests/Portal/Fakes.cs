using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;
using Critiq.Shared.Email;

namespace Critiq.Analytics.Tests.Portal;

internal sealed class FakeMatomo : IMatomoClient
{
    public int Calls { get; private set; }

    public Task<IReadOnlyList<MatomoSite>> GetSitesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MatomoSite>>([new MatomoSite(1, "Carnival", "https://baltimorecarnival.org", "America/New_York")]);

    public Task<VisitsSummary> GetVisitsSummaryAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(new VisitsSummary { Visits = 1000, Pageviews = 3000, BounceRatePercent = 40, AvgSecondsOnSite = 95 });
    }

    public Task<IReadOnlyList<SeriesPoint>> GetDailyVisitsAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SeriesPoint>>([.. Enumerable.Range(0, range.Days).Select(i => new SeriesPoint(range.Start.AddDays(i), 10 + i))]);

    public Task<IReadOnlyList<ReportRow>> GetTopPagesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) => Rows("/tickets");

    public Task<IReadOnlyList<ReportRow>> GetChannelsAsync(int siteId, DateRange range, CancellationToken ct = default) => Rows("Direct Entry");

    public Task<IReadOnlyList<ReportRow>> GetReferrersAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) => Rows("facebook.com");

    public Task<IReadOnlyList<ReportRow>> GetEventCategoriesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) => Rows("Tickets");

    public Task<IReadOnlyList<ReportRow>> GetEventActionsAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) => Rows("Click");

    public Task<IReadOnlyList<GoalResult>> GetGoalsAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<GoalResult>>([new GoalResult(1, "Ticket click", 120, 12, 0)]);

    public Task<IReadOnlyList<ReportRow>> GetDeviceTypesAsync(int siteId, DateRange range, CancellationToken ct = default) => Rows("Smartphone");

    private static Task<IReadOnlyList<ReportRow>> Rows(string label) =>
        Task.FromResult<IReadOnlyList<ReportRow>>([new ReportRow(label, 50, 75)]);
}

internal sealed class CapturingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}
