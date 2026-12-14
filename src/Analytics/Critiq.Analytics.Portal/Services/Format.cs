using System.Globalization;

namespace Critiq.Analytics.Portal.Services;

/// <summary>Number and duration formatting shared by the dashboard and report emails.</summary>
public static class Format
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public static string Number(long value) => value.ToString("N0", Culture);

    public static string Number(long? value) => value is null ? "–" : Number(value.Value);

    public static string Percent(double value) => value.ToString("0.#", Culture) + "%";

    public static string Decimal(double value) => value.ToString("0.0", Culture);

    public static string Money(decimal value) => value.ToString("C0", Culture);

    public static string Duration(double seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, Math.Round(seconds)));
        return ts.TotalHours >= 1 ? $"{(int)ts.TotalHours}h {ts.Minutes:00}m" : $"{ts.Minutes}m {ts.Seconds:00}s";
    }

    /// <summary>"+12.5%" / "−3%" / null when there is no previous value.</summary>
    public static string? Change(double? change) => change switch
    {
        null => null,
        > 0 => "+" + change.Value.ToString("0.#", Culture) + "%",
        < 0 => "−" + Math.Abs(change.Value).ToString("0.#", Culture) + "%",
        _ => "0%",
    };
}
