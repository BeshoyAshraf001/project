namespace DAL.Entities;

/// <summary>Phone catalog record used by search and comparison features.</summary>
public class Phone
{
    public int Id { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public decimal IndicativePrice { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Processor { get; set; } = string.Empty;
    public string Ram { get; set; } = string.Empty;
    public string Storage { get; set; } = string.Empty;
    public string Camera { get; set; } = string.Empty;
    public string Battery { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public string SpecsSummary { get; set; } = string.Empty;
    public bool IsNew { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
