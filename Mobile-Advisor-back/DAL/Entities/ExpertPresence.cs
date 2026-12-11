namespace DAL.Entities;

/// <summary>
/// Represents the expert Presence domain data persisted by the application, including its state and relationships.
/// </summary>
public class ExpertPresence
{
    public string ExpertId { get; set; } = string.Empty;

    public bool IsOnline { get; set; }

    public DateTime LastSeenAt { get; set; }
}
