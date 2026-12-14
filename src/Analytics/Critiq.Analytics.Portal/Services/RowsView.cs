using Critiq.Analytics.Matomo.Models;

namespace Critiq.Analytics.Portal.Services;

/// <summary>View model for the _Rows partial: a titled table of report rows with inline bars.</summary>
public sealed record RowsView(string Title, string LabelHeader, string CountHeader, IReadOnlyList<ReportRow> Rows, bool UseVisits = false);
