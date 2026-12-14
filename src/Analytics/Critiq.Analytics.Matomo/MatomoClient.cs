using System.Globalization;
using System.Text.Json;
using Critiq.Analytics.Matomo.Internal;
using Critiq.Analytics.Matomo.Models;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Matomo;

/// <summary>
/// Calls the Matomo HTTP Reporting API. Requests are POSTed so the token never
/// appears in URLs or web-server logs.
/// See https://developer.matomo.org/api-reference/reporting-api.
/// </summary>
public sealed class MatomoClient(HttpClient http, IOptions<MatomoOptions> options) : IMatomoClient
{
    private readonly MatomoOptions _options = options.Value;

    public async Task<IReadOnlyList<MatomoSite>> GetSitesAsync(CancellationToken ct = default)
    {
        using var doc = await CallAsync("SitesManager.getSitesWithAtLeastViewAccess", [], ct);
        return Json.Rows(doc.RootElement)
            .Select(r => new MatomoSite(
                (int)Json.Long(r, "idsite"),
                Json.String(r, "name"),
                Json.String(r, "main_url"),
                Json.String(r, "timezone")))
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<VisitsSummary> GetVisitsSummaryAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        var visitsTask = CallAsync("VisitsSummary.get", RangeArgs(siteId, range), ct);
        var actionsTask = CallAsync("Actions.get", RangeArgs(siteId, range), ct);
        using var visits = await visitsTask;
        using var actions = await actionsTask;
        return ParseVisitsSummary(visits.RootElement, actions.RootElement);
    }

    public async Task<IReadOnlyList<SeriesPoint>> GetDailyVisitsAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        var args = new Dictionary<string, string>
        {
            ["idSite"] = Invariant(siteId),
            ["period"] = "day",
            ["date"] = range.ToMatomoDate(),
        };
        using var doc = await CallAsync("VisitsSummary.get", args, ct);
        return ParseDailySeries(doc.RootElement, range);
    }

    public Task<IReadOnlyList<ReportRow>> GetTopPagesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        GetRowsAsync("Actions.getPageUrls", siteId, range, limit, "nb_hits", ct, ("flat", "1"));

    public Task<IReadOnlyList<ReportRow>> GetChannelsAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        GetRowsAsync("Referrers.getReferrerType", siteId, range, 10, "nb_visits", ct);

    public Task<IReadOnlyList<ReportRow>> GetReferrersAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        GetRowsAsync("Referrers.getAll", siteId, range, limit, "nb_visits", ct);

    public Task<IReadOnlyList<ReportRow>> GetEventCategoriesAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        GetRowsAsync("Events.getCategory", siteId, range, limit, "nb_events", ct);

    public Task<IReadOnlyList<ReportRow>> GetEventActionsAsync(int siteId, DateRange range, int limit = 10, CancellationToken ct = default) =>
        GetRowsAsync("Events.getAction", siteId, range, limit, "nb_events", ct);

    public Task<IReadOnlyList<ReportRow>> GetDeviceTypesAsync(int siteId, DateRange range, CancellationToken ct = default) =>
        GetRowsAsync("DevicesDetection.getType", siteId, range, 10, "nb_visits", ct);

    public async Task<IReadOnlyList<GoalResult>> GetGoalsAsync(int siteId, DateRange range, CancellationToken ct = default)
    {
        using var goalsDoc = await CallAsync("Goals.getGoals", new() { ["idSite"] = Invariant(siteId) }, ct);
        var goals = Json.Rows(goalsDoc.RootElement)
            .Select(g => (Id: (int)Json.Long(g, "idgoal"), Name: Json.String(g, "name")))
            .Where(g => g.Id > 0)
            .ToList();

        var results = await Task.WhenAll(goals.Select(async goal =>
        {
            var args = RangeArgs(siteId, range);
            args["idGoal"] = Invariant(goal.Id);
            using var doc = await CallAsync("Goals.get", args, ct);
            var row = FirstObject(doc.RootElement);
            return new GoalResult(
                goal.Id,
                goal.Name,
                Json.Long(row, "nb_conversions"),
                Json.Number(row, "conversion_rate"),
                (decimal)Json.Number(row, "revenue"));
        }));

        return results;
    }

    internal static VisitsSummary ParseVisitsSummary(JsonElement visits, JsonElement actions)
    {
        var v = FirstObject(visits);
        var a = FirstObject(actions);
        if (v.ValueKind != JsonValueKind.Object)
        {
            return VisitsSummary.Empty;
        }

        return new VisitsSummary
        {
            Visits = Json.Long(v, "nb_visits"),
            UniqueVisitors = Json.OptionalLong(v, "nb_uniq_visitors"),
            Actions = Json.Long(v, "nb_actions"),
            Pageviews = Json.Long(a, "nb_pageviews"),
            BounceRatePercent = Json.Number(v, "bounce_rate"),
            AvgSecondsOnSite = Json.Number(v, "avg_time_on_site"),
            ActionsPerVisit = Json.Number(v, "nb_actions_per_visit"),
        };
    }

    internal static IReadOnlyList<SeriesPoint> ParseDailySeries(JsonElement root, DateRange range)
    {
        var byDate = new Dictionary<DateOnly, long>();
        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var day in root.EnumerateObject())
            {
                if (DateOnly.TryParseExact(day.Name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    // Days without data come back as [] rather than an object.
                    byDate[date] = day.Value.ValueKind == JsonValueKind.Object ? Json.Long(day.Value, "nb_visits") : 0;
                }
            }
        }

        // Always return one point per day so charts have no gaps.
        return Enumerable.Range(0, range.Days)
            .Select(i => range.Start.AddDays(i))
            .Select(d => new SeriesPoint(d, byDate.GetValueOrDefault(d)))
            .ToList();
    }

    internal static IReadOnlyList<ReportRow> ParseRows(JsonElement root, string countMetric) =>
        Json.Rows(root)
            .Select(r => new ReportRow(
                Json.String(r, "label"),
                Json.Long(r, "nb_visits"),
                Json.Long(r, countMetric),
                Json.String(r, "url") is { Length: > 0 } url ? url : null))
            .Where(r => r.Label.Length > 0)
            .ToList();

    private async Task<IReadOnlyList<ReportRow>> GetRowsAsync(
        string method, int siteId, DateRange range, int limit, string countMetric, CancellationToken ct,
        params (string Key, string Value)[] extra)
    {
        var args = RangeArgs(siteId, range);
        args["filter_limit"] = Invariant(limit);
        args["filter_sort_column"] = countMetric;
        args["filter_sort_order"] = "desc";
        foreach (var (key, value) in extra)
        {
            args[key] = value;
        }

        using var doc = await CallAsync(method, args, ct);
        return ParseRows(doc.RootElement, countMetric);
    }

    private async Task<JsonDocument> CallAsync(string method, Dictionary<string, string> args, CancellationToken ct)
    {
        var form = new Dictionary<string, string>(args)
        {
            ["module"] = "API",
            ["method"] = method,
            ["format"] = "JSON",
            ["token_auth"] = _options.TokenAuth,
        };

        using var response = await http.PostAsync("index.php", new FormUrlEncodedContent(form), ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new MatomoApiException(method, $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        JsonDocument doc;
        try
        {
            doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }
        catch (JsonException ex)
        {
            throw new MatomoApiException(method, "response was not JSON. Check Matomo:BaseUrl.", ex);
        }

        if (doc.RootElement.ValueKind == JsonValueKind.Object
            && Json.String(doc.RootElement, "result") == "error")
        {
            var message = Json.String(doc.RootElement, "message");
            doc.Dispose();
            throw new MatomoApiException(method, message);
        }

        return doc;
    }

    private static Dictionary<string, string> RangeArgs(int siteId, DateRange range) => new()
    {
        ["idSite"] = Invariant(siteId),
        ["period"] = "range",
        ["date"] = range.ToMatomoDate(),
    };

    /// <summary>Some single-period calls return an object, others a one-element array.</summary>
    private static JsonElement FirstObject(JsonElement root) => root.ValueKind switch
    {
        JsonValueKind.Object => root,
        JsonValueKind.Array => root.EnumerateArray().FirstOrDefault(e => e.ValueKind == JsonValueKind.Object),
        _ => default,
    };

    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);
}
