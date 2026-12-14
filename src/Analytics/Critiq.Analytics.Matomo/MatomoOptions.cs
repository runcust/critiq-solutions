using System.ComponentModel.DataAnnotations;

namespace Critiq.Analytics.Matomo;

/// <summary>Bound from the "Matomo" configuration section.</summary>
public sealed class MatomoOptions
{
    public const string SectionName = "Matomo";

    /// <summary>Root URL of the Matomo install, e.g. https://analytics.critiqsolutions.com/.</summary>
    [Required, Url]
    public string BaseUrl { get; set; } = "https://analytics.critiqsolutions.com/";

    /// <summary>
    /// token_auth of a Matomo user with view access to every client site.
    /// Keep it in user secrets or hosting environment variables, never in appsettings.json.
    /// </summary>
    public string TokenAuth { get; set; } = string.Empty;

    /// <summary>Serve built-in sample data instead of calling Matomo. For demos and local testing only.</summary>
    public bool UseSampleData { get; set; }

    [Range(5, 300)]
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>How long dashboard data is cached in memory. 0 disables caching.</summary>
    [Range(0, 1440)]
    public int CacheMinutes { get; set; } = 10;
}
