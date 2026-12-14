namespace Critiq.Analytics.Tracking;

/// <summary>Bound from the "CritiqAnalytics" configuration section of the client site.</summary>
public sealed class CritiqAnalyticsOptions
{
    public const string SectionName = "CritiqAnalytics";

    /// <summary>Turn tracking off (for example in Development) without removing the tag.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Root URL of the Matomo install.</summary>
    public string TrackerUrl { get; set; } = "https://analytics.critiqsolutions.com/";

    /// <summary>The Matomo site id for this website.</summary>
    public int SiteId { get; set; }

    /// <summary>
    /// Cookieless tracking: no cookies are set, so no consent banner is needed in most jurisdictions.
    /// Returning-visitor detection is less accurate. Keep true unless the client has a consent manager.
    /// </summary>
    public bool Cookieless { get; set; } = true;

    /// <summary>Sends a heartbeat so time-on-page is measured for the last page of a visit.</summary>
    public bool HeartBeat { get; set; } = true;

    /// <summary>Do not track visitors whose browser sends Do Not Track / Global Privacy Control.</summary>
    public bool RespectDoNotTrack { get; set; } = true;

    /// <summary>Optional extra domains treated as internal (e.g. "*.baltimorecarnival.org").</summary>
    public IList<string> Domains { get; } = [];
}
