namespace DAL.Entities;

/// <summary>
/// Represents the chat Message domain data persisted by the application, including its state and relationships.
/// </summary>
public class ChatMessage
{
    public long Id { get; set; }

    public long ConsultationSessionId { get; set; }

    public string SenderId { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }
}
