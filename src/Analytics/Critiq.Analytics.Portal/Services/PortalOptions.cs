namespace Critiq.Analytics.Portal.Services;

/// <summary>Bound from the "Portal" configuration section.</summary>
public sealed class PortalOptions
{
    public const string SectionName = "Portal";

    /// <summary>Public URL of this portal, used for links in notification emails.</summary>
    public string BaseUrl { get; set; } = "https://insights.critiqsolutions.com/";

    /// <summary>IANA time zone used to decide what "yesterday" and "last month" mean.</summary>
    public string TimeZoneId { get; set; } = "America/New_York";

    /// <summary>Critiq staff who are told when a draft is ready or waiting for review.</summary>
    public IList<string> InternalRecipients { get; } = [];

    /// <summary>Internal address blind-copied on every report sent to a client, for the record.</summary>
    public string? ClientSendBcc { get; set; }

    /// <summary>Reply-To on client emails so replies reach a person, not a no-reply box.</summary>
    public string? ClientReplyTo { get; set; }

    /// <summary>When true, the person who approves a report must not be the person who created it.</summary>
    public bool RequireSecondApprover { get; set; }

    public MonthlyDraftOptions MonthlyDrafts { get; set; } = new();
}

public sealed class MonthlyDraftOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>Local hour (in <see cref="PortalOptions.TimeZoneId"/>) after which last month's drafts are created.</summary>
    public int RunAfterLocalHour { get; set; } = 6;

    public int CheckIntervalMinutes { get; set; } = 60;
}
