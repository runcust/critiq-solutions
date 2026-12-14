using System.Text.Json;
using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Portal.Services;

public static class SnapshotSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(AnalyticsSnapshot snapshot) => JsonSerializer.Serialize(snapshot, Options);

    public static AnalyticsSnapshot? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == "{}")
        {
            return null;
        }

        return JsonSerializer.Deserialize<AnalyticsSnapshot>(json, Options);
    }
}
