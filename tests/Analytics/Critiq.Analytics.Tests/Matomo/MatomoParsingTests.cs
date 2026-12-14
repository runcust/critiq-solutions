using System.Text.Json;
using Critiq.Analytics.Matomo;
using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Tests.Matomo;

public class MatomoParsingTests
{
    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public void VisitsSummary_reads_numbers_numeric_strings_and_percent_strings()
    {
        var visits = Parse("""{"nb_visits":"1,234","nb_uniq_visitors":900,"nb_actions":4000,"bounce_rate":"42%","avg_time_on_site":125,"nb_actions_per_visit":3.2}""");
        var actions = Parse("""{"nb_pageviews":3500}""");

        var summary = MatomoClient.ParseVisitsSummary(visits, actions);

        Assert.Equal(1234, summary.Visits);
        Assert.Equal(900, summary.UniqueVisitors);
        Assert.Equal(3500, summary.Pageviews);
        Assert.Equal(42, summary.BounceRatePercent);
        Assert.Equal(125, summary.AvgSecondsOnSite);
    }

    [Fact]
    public void VisitsSummary_without_unique_visitors_leaves_it_null()
    {
        var summary = MatomoClient.ParseVisitsSummary(Parse("""{"nb_visits":5}"""), Parse("[]"));
        Assert.Null(summary.UniqueVisitors);
        Assert.Equal(0, summary.Pageviews);
    }

    [Fact]
    public void VisitsSummary_with_no_data_is_empty()
    {
        Assert.Equal(VisitsSummary.Empty, MatomoClient.ParseVisitsSummary(Parse("[]"), Parse("[]")));
    }

    [Fact]
    public void Daily_series_fills_missing_and_empty_days_with_zero()
    {
        var range = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 4));
        var json = Parse("""{"2026-11-01":{"nb_visits":10},"2026-11-02":[],"2026-11-04":{"nb_visits":"7"}}""");

        var series = MatomoClient.ParseDailySeries(json, range);

        Assert.Equal([10L, 0L, 0L, 7L], series.Select(p => p.Value));
        Assert.Equal(range.Start, series[0].Date);
    }

    [Fact]
    public void Rows_parse_from_array_and_skip_blank_labels()
    {
        var json = Parse("""[{"label":"Tickets","nb_visits":30,"nb_events":45},{"label":"","nb_visits":1,"nb_events":1},{"label":"Donations","nb_visits":"5","nb_events":"6"}]""");

        var rows = MatomoClient.ParseRows(json, "nb_events");

        Assert.Equal(2, rows.Count);
        Assert.Equal(new ReportRow("Tickets", 30, 45), rows[0]);
        Assert.Equal(6, rows[1].Count);
    }

    [Fact]
    public void Rows_parse_from_object_keyed_by_id()
    {
        var rows = MatomoClient.ParseRows(Parse("""{"1":{"label":"Desktop","nb_visits":3}}"""), "nb_visits");
        Assert.Single(rows);
    }
}
