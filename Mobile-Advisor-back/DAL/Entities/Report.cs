using DAL.Enums.Reports;
using DAL.User;

namespace DAL.Entities;

/// <summary>
/// Represents the report domain data persisted by the application, including its state and relationships.
/// </summary>
public class Report
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ReporterId { get; set; } = string.Empty;
    public AppUser Reporter { get; set; } = null!;

    public Guid? ConsultationId { get; set; }
    public Consultation? Consultation { get; set; }

    public Guid? ReviewId { get; set; }
    public Review? Review { get; set; }

    public string Reason { get; set; } = string.Empty;
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public string? AdminActionNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}
