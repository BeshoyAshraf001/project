namespace DAL.Entities;

/// <summary>
/// Represents the session Event domain data persisted by the application, including its state and relationships.
/// </summary>
public class SessionEvent
{
    public long Id { get; set; }

    public long ConsultationSessionId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string ActorId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
