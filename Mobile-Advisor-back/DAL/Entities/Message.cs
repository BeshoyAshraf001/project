namespace DAL.Entities;

/// <summary>
/// Represents the message domain data persisted by the application, including its state and relationships.
/// </summary>
public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public string SenderId { get; set; } = string.Empty;

    public string SenderRole { get; set; } = "customer";

    public string Text { get; set; } = string.Empty;

    public string? MediaStoragePath { get; set; }
    public string? MediaContentType { get; set; }
    public string? MediaName { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }
}
