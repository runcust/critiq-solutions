using System.ComponentModel.DataAnnotations;

namespace Critiq.Analytics.Portal.Data;

/// <summary>A client website tracked in Matomo, and who receives its reviewed reports.</summary>
public sealed class ClientSite
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Client name")]
    public string ClientName { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Site name")]
    public string Name { get; set; } = string.Empty;

    [Required, Url, StringLength(300)]
    public string Url { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    [Display(Name = "Matomo site ID")]
    public int MatomoSiteId { get; set; }

    /// <summary>Comma- or semicolon-separated client addresses that receive approved reports.</summary>
    /// <remarks>Optional. Model binding turns an empty form field into null, so null is stored as "".</remarks>
    [StringLength(1000)]
    [Display(Name = "Client report recipients")]
    public string ReportRecipients
    {
        get => _reportRecipients;
        set => _reportRecipients = value ?? string.Empty;
    }

    private string _reportRecipients = string.Empty;

    /// <summary>When true, a draft for the previous month is created automatically on the 1st.</summary>
    [Display(Name = "Create a monthly draft automatically")]
    public bool AutoMonthlyDraft { get; set; } = true;

    public bool Active { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public List<ClientReport> Reports { get; set; } = [];

    public IReadOnlyList<string> RecipientList() =>
        ReportRecipients.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
