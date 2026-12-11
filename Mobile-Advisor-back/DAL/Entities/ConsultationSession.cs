using DAL.Enums.Consultations;

namespace DAL.Entities;

/// <summary>
/// Represents the consultation Session domain data persisted by the application, including its state and relationships.
/// </summary>
public class ConsultationSession
{
    public long Id { get; set; }

    public string ClientId { get; set; } = string.Empty;

    public string ExpertId { get; set; } = string.Empty;

    public ConsultationStatus Status { get; set; }

    public decimal Price { get; set; }

    public string Currency { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = [];
}
