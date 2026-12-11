using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BLL.DTOs.MobileAdvisor;

/// <summary>
/// Transfers create Consultation Request Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class CreateConsultationRequestDto
{
    /// <summary>
    /// Gets or sets type, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string Type { get; set; } = "used"; // "new", "used", "general"
    /// <summary>
    /// Gets or sets model, a value carried by this data transfer object.
    /// </summary>
    [StringLength(100, ErrorMessage = "Phone model cannot exceed 100 characters.")]
    public string? Model { get; set; }
    /// <summary>
    /// Gets or sets budget, a value carried by this data transfer object.
    /// </summary>
    [Range(typeof(decimal), "0.01", "100000000", ErrorMessage = "Budget must be greater than 0 and no more than 100,000,000.")]
    public decimal? Budget { get; set; }
    public decimal? AskingPrice { get; set; }
    public string? Usage { get; set; }
    public string? Topic { get; set; }
    /// <summary>
    /// Gets or sets condition, a value carried by this data transfer object.
    /// </summary>
    [StringLength(2000, ErrorMessage = "Condition cannot exceed 2,000 characters.")]
    public string? Condition { get; set; }
    /// <summary>
    /// Gets or sets requirements, a value carried by this data transfer object.
    /// </summary>
    [StringLength(2000, ErrorMessage = "Requirements cannot exceed 2,000 characters.")]
    public string? Requirements { get; set; }
    /// <summary>
    /// Gets or sets question, a value carried by this data transfer object.
    /// </summary>
    [StringLength(4000, ErrorMessage = "Question cannot exceed 4,000 characters.")]
    public string? Question { get; set; }
    /// <summary>
    /// Gets or sets photos, a value carried by this data transfer object.
    /// </summary>
    public List<IFormFile>? Photos { get; set; }
}

/// <summary>
/// Transfers assign Expert Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class AssignExpertDto
{
    /// <summary>
    /// Gets or sets request Id, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public Guid RequestId { get; set; }
    /// <summary>
    /// Gets or sets expert Id, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public int ExpertId { get; set; }
}

/// <summary>
/// Transfers expert Review Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ExpertReviewDto
{
    /// <summary>
    /// Gets or sets accepted, a value carried by this data transfer object.
    /// </summary>
    public bool Accepted { get; set; }
    /// <summary>
    /// Gets or sets proposed Price, a value carried by this data transfer object.
    /// </summary>
    [Range(0, 100000)]
    public decimal? ProposedPrice { get; set; }
    /// <summary>
    /// Gets or sets note, a value carried by this data transfer object.
    /// </summary>
    public string? Note { get; set; }
}

/// <summary>
/// Transfers customer Price Approval Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class CustomerPriceApprovalDto
{
    /// <summary>
    /// Gets or sets approved, a value carried by this data transfer object.
    /// </summary>
    public bool Approved { get; set; }
}

/// <summary>
/// Transfers submit Recommendation Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class SubmitRecommendationDto
{
    /// <summary>
    /// Gets or sets text Ar, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string TextAr { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets text En, a value carried by this data transfer object.
    /// </summary>
    public string? TextEn { get; set; }
    /// <summary>
    /// Gets or sets initial Evaluation, a value carried by this data transfer object.
    /// </summary>
    public string? InitialEvaluation { get; set; }
    /// <summary>
    /// Gets or sets price Range, a value carried by this data transfer object.
    /// </summary>
    public string? PriceRange { get; set; }
    /// <summary>
    /// Gets or sets inspection Points, a value carried by this data transfer object.
    /// </summary>
    public string? InspectionPoints { get; set; }
}

/// <summary>
/// Transfers send Message Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class SendMessageDto
{
    /// <summary>
    /// Gets or sets text, a value carried by this data transfer object.
    /// </summary>
    [Required, MinLength(1), MaxLength(2000)]
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Transfers submit Rating Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class SubmitRatingDto
{
    /// <summary>
    /// Gets or sets score, a value carried by this data transfer object.
    /// </summary>
    [Range(1, 5)]
    public int Score { get; set; }
    /// <summary>
    /// Gets or sets comment, a value carried by this data transfer object.
    /// </summary>
    [MaxLength(1000)]
    public string? Comment { get; set; }
}

/// <summary>
/// Transfers attachment Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class AttachmentDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets file Name, a value carried by this data transfer object.
    /// </summary>
    public string FileName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets content Type, a value carried by this data transfer object.
    /// </summary>
    public string ContentType { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets file Size, a value carried by this data transfer object.
    /// </summary>
    public long FileSize { get; set; }
    /// <summary>
    /// Gets or sets url, a value carried by this data transfer object.
    /// </summary>
    public string Url { get; set; } = string.Empty;
}

/// <summary>
/// Transfers consultation Request Details Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ConsultationRequestDetailsDto
{
    /// <summary>
    /// Gets or sets type, a value carried by this data transfer object.
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets model, a value carried by this data transfer object.
    /// </summary>
    public string? Model { get; set; }
    /// <summary>
    /// Gets or sets desired Price, a value carried by this data transfer object.
    /// </summary>
    public MoneyDto? DesiredPrice { get; set; }
    /// <summary>
    /// Gets or sets condition, a value carried by this data transfer object.
    /// </summary>
    public string? Condition { get; set; }
    /// <summary>
    /// Gets or sets requirements, a value carried by this data transfer object.
    /// </summary>
    public string? Requirements { get; set; }
    /// <summary>
    /// Gets or sets question, a value carried by this data transfer object.
    /// </summary>
    public string? Question { get; set; }
    /// <summary>
    /// Gets or sets photos, a value carried by this data transfer object.
    /// </summary>
    public List<AttachmentDto> Photos { get; set; } = new();
}

/// <summary>
/// Transfers recommendation Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class RecommendationDto
{
    /// <summary>
    /// Gets or sets text, a value carried by this data transfer object.
    /// </summary>
    public LocalizedTextDto Text { get; set; } = new();
    /// <summary>
    /// Gets or sets initial Evaluation, a value carried by this data transfer object.
    /// </summary>
    public string? InitialEvaluation { get; set; }
    /// <summary>
    /// Gets or sets price Range, a value carried by this data transfer object.
    /// </summary>
    public string? PriceRange { get; set; }
    /// <summary>
    /// Gets or sets inspection Points, a value carried by this data transfer object.
    /// </summary>
    public string? InspectionPoints { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Transfers rating Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class RatingDto
{
    /// <summary>
    /// Gets or sets score, a value carried by this data transfer object.
    /// </summary>
    public int Score { get; set; }
    /// <summary>
    /// Gets or sets comment, a value carried by this data transfer object.
    /// </summary>
    public string? Comment { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Transfers consultation Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ConsultationDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets title, a value carried by this data transfer object.
    /// </summary>
    public string Title { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets status, a value carried by this data transfer object.
    /// </summary>
    public string Status { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets agreed Price, a value carried by this data transfer object.
    /// </summary>
    public MoneyDto AgreedPrice { get; set; } = new();
    /// <summary>
    /// Gets or sets customer Price Approved, a value carried by this data transfer object.
    /// </summary>
    public bool CustomerPriceApproved { get; set; }
    /// <summary>
    /// Gets or sets payment Status, a value carried by this data transfer object.
    /// </summary>
    public string? PaymentStatus { get; set; }
    /// <summary>
    /// Gets or sets request, a value carried by this data transfer object.
    /// </summary>
    public ConsultationRequestDetailsDto Request { get; set; } = new();
    /// <summary>
    /// Gets or sets expert, a value carried by this data transfer object.
    /// </summary>
    public ExpertDto? Expert { get; set; }
    /// <summary>
    /// Gets or sets recommendation, a value carried by this data transfer object.
    /// </summary>
    public RecommendationDto? Recommendation { get; set; }
    /// <summary>
    /// Gets or sets rating, a value carried by this data transfer object.
    /// </summary>
    public RatingDto? Rating { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Transfers message Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class MessageDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets consultation Id, a value carried by this data transfer object.
    /// </summary>
    public Guid ConsultationId { get; set; }
    /// <summary>
    /// Gets or sets sender Role, a value carried by this data transfer object.
    /// </summary>
    public string SenderRole { get; set; } = "customer";
    /// <summary>
    /// Gets or sets the sender display name in Arabic.
    /// </summary>
    public string SenderNameAr { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the sender display name in English.
    /// </summary>
    public string SenderNameEn { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets text, a value carried by this data transfer object.
    /// </summary>
    public string Text { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets sent At, a value carried by this data transfer object.
    /// </summary>
    public DateTime SentAt { get; set; }
}

