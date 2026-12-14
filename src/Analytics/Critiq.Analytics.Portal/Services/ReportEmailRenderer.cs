using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Critiq.Analytics.Matomo.Models;
using Critiq.Analytics.Portal.Data;

namespace Critiq.Analytics.Portal.Services;

/// <summary>
/// Renders a client report as a self-contained, table-based HTML email with inline styles,
/// which is what email clients (Outlook, Gmail) reliably display. The Preview page uses the same HTML.
/// Internal notes are never included.
/// </summary>
public static class ReportEmailRenderer
{
    // Brand tokens (keep in step with /branding/tokens.css).
    private const string Navy = "#14213D";
    private const string Amber = "#FCA311";
    private const string Ink = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Line = "#E5E7EB";
    private const string Up = "#12805C";
    private const string Down = "#C0362C";

    private static readonly HtmlEncoder Html = HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All);

    public static string Subject(ClientReport report) => report.Title;

    public static string RenderHtml(ClientReport report, AnalyticsSnapshot? s)
    {
        ArgumentNullException.ThrowIfNull(report);
        var site = report.ClientSite;
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">");
        sb.Append(CultureInfo.InvariantCulture, $"<title>{E(report.Title)}</title></head>");
        sb.Append(CultureInfo.InvariantCulture, $"<body style=\"margin:0;padding:0;background:#F3F4F6;font-family:Segoe UI,Helvetica,Arial,sans-serif;color:{Ink};\">");
        sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#F3F4F6;\"><tr><td align=\"center\" style=\"padding:24px 12px;\">");
        sb.Append("<table role=\"presentation\" width=\"640\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:640px;width:100%;background:#ffffff;border-radius:8px;overflow:hidden;\">");

        // Header
        sb.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"background:{Navy};padding:24px 28px;\">");
        sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:13px;letter-spacing:3px;font-weight:700;color:{Amber};\">CRITIQ&nbsp;INSIGHTS</div>");
        sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:22px;font-weight:600;color:#ffffff;margin-top:6px;\">{E(site?.Name ?? report.Title)}</div>");
        sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:14px;color:#CBD5E1;margin-top:4px;\">{E(new DateRange(report.PeriodStart, report.PeriodEnd).ToString())}</div>");
        sb.Append("</td></tr>");

        sb.Append("<tr><td style=\"padding:24px 28px 8px;\">");
        Section(sb, "Summary", report.Summary);

        if (s is not null)
        {
            Kpis(sb, s);
        }

        Section(sb, "Highlights", report.Highlights);

        if (s is not null)
        {
            Goals(sb, s.Goals);
            Table(sb, "Ticket, donation and other key clicks", "Event", "Clicks", s.EventCategories.Take(8));
            Table(sb, "Where visitors came from", "Channel", "Visits", s.Channels.Select(r => r with { Count = r.Visits }).Take(6));
            Table(sb, "Most viewed pages", "Page", "Views", s.TopPages.Take(8));
        }

        Section(sb, "Recommendations", report.Recommendations);
        sb.Append("</td></tr>");

        // Footer
        sb.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:16px 28px 24px;border-top:1px solid {Line};font-size:12px;color:{Muted};\">");
        sb.Append("Prepared and reviewed by Critiq Solutions. Visitor data is collected without cookies and with anonymized IP addresses.");
        sb.Append("<br>Questions about this report? Just reply to this email.");
        sb.Append("</td></tr></table></td></tr></table></body></html>");
        return sb.ToString();
    }

    public static string RenderText(ClientReport report, AnalyticsSnapshot? s)
    {
        ArgumentNullException.ThrowIfNull(report);
        var sb = new StringBuilder();
        sb.AppendLine(report.Title);
        sb.AppendLine(new DateRange(report.PeriodStart, report.PeriodEnd).ToString());
        sb.AppendLine();
        AppendText(sb, "Summary", report.Summary);
        if (s is not null)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"Visits: {Format.Number(s.Summary.Visits)}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"Pageviews: {Format.Number(s.Summary.Pageviews)}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"Average visit: {Format.Duration(s.Summary.AvgSecondsOnSite)}");
            foreach (var g in s.Goals)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"{g.Name}: {Format.Number(g.Conversions)} conversions");
            }

            sb.AppendLine();
        }

        AppendText(sb, "Highlights", report.Highlights);
        AppendText(sb, "Recommendations", report.Recommendations);
        sb.AppendLine("Prepared and reviewed by Critiq Solutions.");
        return sb.ToString();
    }

    private static void Kpis(StringBuilder sb, AnalyticsSnapshot s)
    {
        var cur = s.Summary;
        var prev = s.PreviousSummary;
        var tiles = new (string Label, string Value, double? Change, bool LowerIsBetter)[]
        {
            ("Visits", Format.Number(cur.Visits), AnalyticsSnapshot.Change(cur.Visits, prev.Visits), false),
            ("Pageviews", Format.Number(cur.Pageviews), AnalyticsSnapshot.Change(cur.Pageviews, prev.Pageviews), false),
            ("Avg. visit", Format.Duration(cur.AvgSecondsOnSite), AnalyticsSnapshot.Change(cur.AvgSecondsOnSite, prev.AvgSecondsOnSite), false),
            ("Bounce rate", Format.Percent(cur.BounceRatePercent), AnalyticsSnapshot.Change(cur.BounceRatePercent, prev.BounceRatePercent), true),
        };

        sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:8px 0 20px;\"><tr>");
        foreach (var t in tiles)
        {
            var good = t.Change is not null && (t.LowerIsBetter ? t.Change < 0 : t.Change > 0);
            var color = t.Change is null or 0 ? Muted : good ? Up : Down;
            sb.Append(CultureInfo.InvariantCulture, $"<td width=\"25%\" style=\"padding:12px;border:1px solid {Line};border-radius:6px;\" valign=\"top\">");
            sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:12px;color:{Muted};text-transform:uppercase;letter-spacing:1px;\">{E(t.Label)}</div>");
            sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:22px;font-weight:700;color:{Navy};margin-top:4px;\">{E(t.Value)}</div>");
            if (Format.Change(t.Change) is { } change)
            {
                sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:12px;color:{color};margin-top:2px;\">{E(change)} vs previous period</div>");
            }

            sb.Append("</td>");
        }

        sb.Append("</tr></table>");
    }

    private static void Goals(StringBuilder sb, IReadOnlyList<GoalResult> goals)
    {
        if (goals.Count == 0)
        {
            return;
        }

        Heading(sb, "Goals");
        sb.Append(CultureInfo.InvariantCulture, $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin-bottom:20px;font-size:14px;\">");
        foreach (var g in goals)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:6px 0;border-bottom:1px solid {Line};\">{E(g.Name)}</td>");
            sb.Append(CultureInfo.InvariantCulture, $"<td align=\"right\" style=\"padding:6px 0;border-bottom:1px solid {Line};font-weight:600;\">{Format.Number(g.Conversions)}</td>");
            sb.Append(CultureInfo.InvariantCulture, $"<td align=\"right\" style=\"padding:6px 0 6px 12px;border-bottom:1px solid {Line};color:{Muted};\">{Format.Percent(g.ConversionRatePercent)} of visits</td></tr>");
        }

        sb.Append("</table>");
    }

    private static void Table(StringBuilder sb, string title, string labelHeader, string countHeader, IEnumerable<ReportRow> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0)
        {
            return;
        }

        Heading(sb, title);
        sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin-bottom:20px;font-size:14px;\">");
        sb.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:4px 0;font-size:12px;color:{Muted};\">{E(labelHeader)}</td><td align=\"right\" style=\"padding:4px 0;font-size:12px;color:{Muted};\">{E(countHeader)}</td></tr>");
        foreach (var r in list)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<tr><td style=\"padding:6px 8px 6px 0;border-top:1px solid {Line};word-break:break-all;\">{E(r.Label)}</td>");
            sb.Append(CultureInfo.InvariantCulture, $"<td align=\"right\" style=\"padding:6px 0;border-top:1px solid {Line};font-weight:600;\">{Format.Number(r.Count)}</td></tr>");
        }

        sb.Append("</table>");
    }

    private static void Section(StringBuilder sb, string title, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        Heading(sb, title);
        sb.Append("<div style=\"font-size:15px;line-height:1.55;margin-bottom:20px;\">").Append(RenderParagraphs(text)).Append("</div>");
    }

    private static void Heading(StringBuilder sb, string title) =>
        sb.Append(CultureInfo.InvariantCulture, $"<div style=\"font-size:16px;font-weight:700;color:{Navy};margin:4px 0 8px;\">{E(title)}</div>");

    /// <summary>Plain text to HTML: blank lines split paragraphs and lines starting with "- " or "* " become a bullet list.</summary>
    internal static string RenderParagraphs(string text)
    {
        var sb = new StringBuilder();
        var blocks = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var block in blocks)
        {
            var lines = block.Split('\n', StringSplitOptions.TrimEntries);
            if (lines.All(l => l.StartsWith("- ", StringComparison.Ordinal) || l.StartsWith("* ", StringComparison.Ordinal)))
            {
                sb.Append("<ul style=\"margin:0 0 12px;padding-left:20px;\">");
                foreach (var line in lines)
                {
                    sb.Append("<li style=\"margin-bottom:4px;\">").Append(E(line[2..])).Append("</li>");
                }

                sb.Append("</ul>");
            }
            else
            {
                sb.Append("<p style=\"margin:0 0 12px;\">").Append(string.Join("<br>", lines.Select(E))).Append("</p>");
            }
        }

        return sb.ToString();
    }

    private static void AppendText(StringBuilder sb, string title, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        sb.AppendLine(title.ToUpperInvariant());
        sb.AppendLine(text.Trim());
        sb.AppendLine();
    }

    private static string E(string value) => Html.Encode(value);
}
