using System.Globalization;
using System.Text.Json;

namespace Critiq.Analytics.Matomo.Internal;

/// <summary>
/// Tolerant readers for Matomo JSON. Matomo mixes numbers, numeric strings and
/// percent strings ("42%") for the same metric depending on version and period.
/// </summary>
internal static class Json
{
    public static double Number(JsonElement obj, string name)
    {
        if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(name, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String => ParseNumber(value.GetString()),
            JsonValueKind.True => 1,
            _ => 0,
        };
    }

    public static long Long(JsonElement obj, string name) => (long)Math.Round(Number(obj, name));

    public static long? OptionalLong(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null
            ? Long(obj, name)
            : null;

    public static string String(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString() ?? string.Empty,
                JsonValueKind.Number => value.GetRawText(),
                _ => string.Empty,
            }
            : string.Empty;

    /// <summary>Enumerates rows whether Matomo returned an array or an object keyed by id.</summary>
    public static IEnumerable<JsonElement> Rows(JsonElement root) => root.ValueKind switch
    {
        JsonValueKind.Array => root.EnumerateArray(),
        JsonValueKind.Object => root.EnumerateObject().Select(p => p.Value).Where(v => v.ValueKind == JsonValueKind.Object),
        _ => [],
    };

    internal static double ParseNumber(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        var cleaned = text.Trim().TrimEnd('%').Replace(",", string.Empty, StringComparison.Ordinal).Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }
}
