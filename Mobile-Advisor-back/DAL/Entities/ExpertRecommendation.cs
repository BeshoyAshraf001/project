namespace DAL.Entities;

/// <summary>
/// Represents the expert Recommendation domain data persisted by the application, including its state and relationships.
/// </summary>
public class ExpertRecommendation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public int ExpertId { get; set; }
    public ExpertProfile Expert { get; set; } = null!;

    public string TextAr { get; set; } = string.Empty;
    public string TextEn { get; set; } = string.Empty;
    public string? InitialEvaluation { get; set; }
    public string? PriceRange { get; set; }
    public string? InspectionPoints { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
