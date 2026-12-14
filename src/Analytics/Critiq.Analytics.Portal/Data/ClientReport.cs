using System.ComponentModel.DataAnnotations;

namespace Critiq.Analytics.Portal.Data;

public enum ReportStatus
{
    Draft = 0,
    InReview = 1,
    Approved = 2,
    Sent = 3,
}

/// <summary>
/// A client-facing analytics report. The numbers are frozen in <see cref="SnapshotJson"/>
/// when the draft is created (or refreshed), and analysts add the narrative before review.
/// </summary>
public sealed class ClientReport
{
    public int Id { get; set; }

    public int ClientSiteId { get; set; }

    public ClientSite? ClientSite { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public ReportStatus Status { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    [Display(Name = "Executive summary")]
    public string? Summary { get; set; }

    [StringLength(4000)]
    public string? Highlights { get; set; }

    [StringLength(4000)]
    public string? Recommendations { get; set; }

    /// <summary>Notes only Critiq staff see. Never emailed to the client.</summary>
    [StringLength(4000)]
    [Display(Name = "Internal notes")]
    public string? InternalNotes { get; set; }

    /// <summary>Serialized <see cref="Critiq.Analytics.Matomo.Models.AnalyticsSnapshot"/>.</summary>
    public string SnapshotJson { get; set; } = "{}";

    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? SentTo { get; set; }

    public List<ReportActivity> Activity { get; set; } = [];
}

/// <summary>Audit trail of who did what to a report.</summary>
public sealed class ReportActivity
{
    public int Id { get; set; }
    public int ClientReportId { get; set; }
    public DateTimeOffset At { get; set; }
    public string User { get; set; } = string.Empty;

    [StringLength(60)]
    public string Action { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Comment { get; set; }
}
