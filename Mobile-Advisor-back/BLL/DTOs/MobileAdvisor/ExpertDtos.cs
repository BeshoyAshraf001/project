using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BLL.DTOs.MobileAdvisor;

/// <summary>
/// Transfers money Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class MoneyDto
{
    /// <summary>
    /// Gets or sets amount, a value carried by this data transfer object.
    /// </summary>
    public decimal Amount { get; set; }
    /// <summary>
    /// Gets or sets currency, a value carried by this data transfer object.
    /// </summary>
    public string Currency { get; set; } = "EGP";
}

/// <summary>
/// Transfers localized Text Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class LocalizedTextDto
{
    /// <summary>
    /// Gets or sets ar, a value carried by this data transfer object.
    /// </summary>
    public string Ar { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets en, a value carried by this data transfer object.
    /// </summary>
    public string En { get; set; } = string.Empty;
}

/// <summary>
/// Transfers expert Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ExpertDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// Gets or sets user Id, a value carried by this data transfer object.
    /// </summary>
    public string UserId { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name, a value carried by this data transfer object.
    /// </summary>
    public LocalizedTextDto Name { get; set; } = new();
    /// <summary>
    /// Gets or sets bio, a value carried by this data transfer object.
    /// </summary>
    public string Bio { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets experience Years, a value carried by this data transfer object.
    /// </summary>
    public int ExperienceYears { get; set; }
    /// <summary>
    /// Gets or sets approval Status, a value carried by this data transfer object.
    /// </summary>
    public string ApprovalStatus { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets is Available, a value carried by this data transfer object.
    /// </summary>
    public bool IsAvailable { get; set; }
    /// <summary>
    /// Gets or sets is Online, a value carried by this data transfer object.
    /// </summary>
    public bool IsOnline { get; set; }
    /// <summary>
    /// Gets or sets consultation Price, a value carried by this data transfer object.
    /// </summary>
    public MoneyDto ConsultationPrice { get; set; } = new();
    /// <summary>
    /// Gets or sets rating, a value carried by this data transfer object.
    /// </summary>
    public double Rating { get; set; }
    /// <summary>
    /// Gets or sets consultation Count, a value carried by this data transfer object.
    /// </summary>
    public int ConsultationCount { get; set; }
    /// <summary>
    /// Gets or sets specialties, a value carried by this data transfer object.
    /// </summary>
    public List<string> Specialties { get; set; } = new();
}

/// <summary>
/// Transfers update Expert Profile Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class UpdateExpertProfileDto
{
    /// <summary>
    /// Gets or sets name Ar, a value carried by this data transfer object.
    /// </summary>
    [StringLength(100)]
    public string? NameAr { get; set; }
    /// <summary>
    /// Gets or sets name En, a value carried by this data transfer object.
    /// </summary>
    [StringLength(100)]
    public string? NameEn { get; set; }
    /// <summary>
    /// Gets or sets bio, a value carried by this data transfer object.
    /// </summary>
    [StringLength(1000)]
    public string Bio { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets experience Years, a value carried by this data transfer object.
    /// </summary>
    [Range(0, 60)]
    public int ExperienceYears { get; set; }
    /// <summary>
    /// Gets or sets consultation Price, a value carried by this data transfer object.
    /// </summary>
    [Range(0, 100000)]
    public decimal ConsultationPrice { get; set; }

    /// <summary>
    /// Gets or sets is Available, a value carried by this data transfer object.
    /// </summary>
    public bool IsAvailable { get; set; } = true;
    /// <summary>
    /// Gets or sets is Online, a value carried by this data transfer object.
    /// </summary>
    public bool IsOnline { get; set; } = true;
    /// <summary>
    /// Gets or sets specialty Codes, a value carried by this data transfer object.
    /// </summary>
    public List<string> SpecialtyCodes { get; set; } = new();
}

/// <summary>
/// Transfers specialty Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class SpecialtyDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// Gets or sets code, a value carried by this data transfer object.
    /// </summary>
    public string Code { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name Ar, a value carried by this data transfer object.
    /// </summary>
    public string NameAr { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name En, a value carried by this data transfer object.
    /// </summary>
    public string NameEn { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets description, a value carried by this data transfer object.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Multipart upload payload for an expert CV document.
/// </summary>
public class UploadExpertCvDto
{
    [Required]
    public IFormFile File { get; set; } = null!;
}

/// <summary>
/// Metadata describing an expert's uploaded CV document.
/// </summary>
public class ExpertCvMetadataDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}
