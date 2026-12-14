using System.Globalization;
using System.Text;
using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Portal.Services;

/// <summary>Renders a small, dependency-free SVG area chart of a daily series.</summary>
public static class SvgLineChart
{
    public static string Render(IReadOnlyList<SeriesPoint> points, int width = 720, int height = 200)
    {
        if (points.Count == 0)
        {
            return string.Empty;
        }

        const int padLeft = 44, padRight = 12, padTop = 12, padBottom = 28;
        var plotW = width - padLeft - padRight;
        var plotH = height - padTop - padBottom;
        var max = Math.Max(1, NiceCeiling(points.Max(p => p.Value)));
        var step = points.Count > 1 ? plotW / (double)(points.Count - 1) : 0;

        string X(int i) => (padLeft + (i * step)).ToString("0.#", CultureInfo.InvariantCulture);
        string Y(long v) => (padTop + plotH - (v / (double)max * plotH)).ToString("0.#", CultureInfo.InvariantCulture);

        var line = new StringBuilder();
        for (var i = 0; i < points.Count; i++)
        {
            line.Append(i == 0 ? 'M' : 'L').Append(X(i)).Append(',').Append(Y(points[i].Value)).Append(' ');
        }

        var bottom = (padTop + plotH).ToString(CultureInfo.InvariantCulture);
        var area = $"{line}L{X(points.Count - 1)},{bottom} L{X(0)},{bottom} Z";

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg class=\"chart\" viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"Visits per day\" preserveAspectRatio=\"none\">");

        // Horizontal grid lines with labels at 0, 50% and 100% of the scale.
        foreach (var fraction in new[] { 0.0, 0.5, 1.0 })
        {
            var value = (long)(max * fraction);
            var y = Y(value);
            sb.Append(CultureInfo.InvariantCulture,
                $"<line x1=\"{padLeft}\" x2=\"{width - padRight}\" y1=\"{y}\" y2=\"{y}\" class=\"grid\"/>");
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{padLeft - 6}\" y=\"{y}\" class=\"axis\" text-anchor=\"end\" dominant-baseline=\"middle\">{Format.Number(value)}</text>");
        }

        sb.Append(CultureInfo.InvariantCulture, $"<path d=\"{area}\" class=\"area\"/>");
        sb.Append(CultureInfo.InvariantCulture, $"<path d=\"{line}\" class=\"line\" fill=\"none\"/>");

        // First, middle and last date labels.
        foreach (var i in new[] { 0, points.Count / 2, points.Count - 1 }.Distinct())
        {
            var anchor = i == 0 ? "start" : i == points.Count - 1 ? "end" : "middle";
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{X(i)}\" y=\"{height - 8}\" class=\"axis\" text-anchor=\"{anchor}\">{points[i].Date.ToString("MMM d", CultureInfo.InvariantCulture)}</text>");
        }

        for (var i = 0; i < points.Count; i++)
        {
            sb.Append(CultureInfo.InvariantCulture,
                $"<circle cx=\"{X(i)}\" cy=\"{Y(points[i].Value)}\" r=\"3\" class=\"dot\"><title>{points[i].Date.ToString("ddd, MMM d", CultureInfo.InvariantCulture)}: {Format.Number(points[i].Value)} visits</title></circle>");
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    internal static long NiceCeiling(long value)
    {
        if (value <= 10)
        {
            return Math.Max(value, 1);
        }

        var magnitude = (long)Math.Pow(10, Math.Floor(Math.Log10(value)));
        foreach (var m in new[] { 1, 2, 2.5, 5, 10 })
        {
            var candidate = (long)(m * magnitude);
            if (candidate >= value)
            {
                return candidate;
            }
        }

        return 10 * magnitude;
    }
}
