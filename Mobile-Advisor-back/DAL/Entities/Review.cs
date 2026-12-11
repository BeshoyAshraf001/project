using DAL.User;

namespace DAL.Entities;

/// <summary>
/// Represents the review domain data persisted by the application, including its state and relationships.
/// </summary>
public class Review
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public string CustomerId { get; set; } = string.Empty;
    public AppUser Customer { get; set; } = null!;

    public int ExpertId { get; set; }
    public ExpertProfile Expert { get; set; } = null!;

    public int Score { get; set; } // 1..5
    public string? Comment { get; set; }
    public bool IsHidden { get; set; }
    public string? ModerationNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
