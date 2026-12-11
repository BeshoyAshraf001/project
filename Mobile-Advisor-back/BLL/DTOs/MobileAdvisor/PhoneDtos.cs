using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.MobileAdvisor;

/// <summary>
/// Transfers phone Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PhoneDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// Gets or sets brand, a value carried by this data transfer object.
    /// </summary>
    public string Brand { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets model, a value carried by this data transfer object.
    /// </summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets indicative Price, a value carried by this data transfer object.
    /// </summary>
    public decimal IndicativePrice { get; set; }
    /// <summary>
    /// Gets or sets currency, a value carried by this data transfer object.
    /// </summary>
    public string Currency { get; set; } = "EGP";
    /// <summary>
    /// Gets or sets processor, a value carried by this data transfer object.
    /// </summary>
    public string Processor { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets ram, a value carried by this data transfer object.
    /// </summary>
    public string Ram { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets storage, a value carried by this data transfer object.
    /// </summary>
    public string Storage { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets camera, a value carried by this data transfer object.
    /// </summary>
    public string Camera { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets battery, a value carried by this data transfer object.
    /// </summary>
    public string Battery { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets display, a value carried by this data transfer object.
    /// </summary>
    public string Display { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets specs Summary, a value carried by this data transfer object.
    /// </summary>
    public string SpecsSummary { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets is New, a value carried by this data transfer object.
    /// </summary>
    public bool IsNew { get; set; }
    /// <summary>
    /// Gets or sets is Active, a value carried by this data transfer object.
    /// </summary>
    public bool IsActive { get; set; }
}

/// <summary>
/// Transfers upsert Phone Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class UpsertPhoneDto
{
    /// <summary>
    /// Gets or sets brand, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(80)]
    public string Brand { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets model, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(120)]
    public string Model { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets indicative Price, a value carried by this data transfer object.
    /// </summary>
    [Range(0, 500000)]
    public decimal IndicativePrice { get; set; }

    /// <summary>
    /// Gets or sets currency, a value carried by this data transfer object.
    /// </summary>
    public string Currency { get; set; } = "EGP";
    /// <summary>
    /// Gets or sets processor, a value carried by this data transfer object.
    /// </summary>
    public string Processor { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets ram, a value carried by this data transfer object.
    /// </summary>
    public string Ram { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets storage, a value carried by this data transfer object.
    /// </summary>
    public string Storage { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets camera, a value carried by this data transfer object.
    /// </summary>
    public string Camera { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets battery, a value carried by this data transfer object.
    /// </summary>
    public string Battery { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets display, a value carried by this data transfer object.
    /// </summary>
    public string Display { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets specs Summary, a value carried by this data transfer object.
    /// </summary>
    public string SpecsSummary { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets is New, a value carried by this data transfer object.
    /// </summary>
    public bool IsNew { get; set; } = true;
    /// <summary>
    /// Gets or sets is Active, a value carried by this data transfer object.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Transfers compare Phones Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ComparePhonesDto
{
    /// <summary>
    /// Gets or sets phone Ids, a value carried by this data transfer object.
    /// </summary>
    [Required, MinLength(2)]
    public List<int> PhoneIds { get; set; } = new();
}
