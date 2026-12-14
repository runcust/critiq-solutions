using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Portal.Services;

/// <summary>Current date and time in the portal's business time zone.</summary>
public sealed class LocalClock(TimeProvider time, IOptions<PortalOptions> options)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(time.GetUtcNow(), _zone);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    /// <summary>Converts a stored UTC timestamp to the business time zone for display.</summary>
    public DateTimeOffset ToLocal(DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, _zone);
}
