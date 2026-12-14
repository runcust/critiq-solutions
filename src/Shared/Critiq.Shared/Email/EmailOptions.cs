using System.ComponentModel.DataAnnotations;

namespace Critiq.Shared.Email;

/// <summary>
/// Bound from the "Email" configuration section.
/// When <see cref="SmtpHost"/> is empty, messages are written as .eml files to
/// <see cref="PickupDirectory"/> instead of being sent (handy for local development).
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    [Required, EmailAddress]
    public string FromAddress { get; set; } = "reports@critiqsolutions.com";

    public string FromName { get; set; } = "Critiq Solutions";

    public string? SmtpHost { get; set; }

    public int SmtpPort { get; set; } = 587;

    /// <summary>Auto, StartTls, SslOnConnect or None.</summary>
    public string Security { get; set; } = "Auto";

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string PickupDirectory { get; set; } = "App_Data/mail-pickup";
}
