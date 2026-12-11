namespace DAL.Entities;

/// <summary>Catalog entry for a consultation or expert specialty.</summary>
public class Specialty
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty; // e.g. "new", "used", "general"
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<ExpertSpecialty> ExpertSpecialties { get; set; } = new List<ExpertSpecialty>();
}
