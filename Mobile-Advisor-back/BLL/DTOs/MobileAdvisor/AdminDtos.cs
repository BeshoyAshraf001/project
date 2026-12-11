using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.MobileAdvisor;

/// <summary>
/// Transfers expert Approval Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ExpertApprovalDto
{
    /// <summary>
    /// Gets or sets approved, a value carried by this data transfer object.
    /// </summary>
    public bool Approved { get; set; }

    /// <summary>
    /// Gets or sets optional rejection reason recorded when rejecting an expert application.
    /// </summary>
    [MaxLength(1000)]
    public string? RejectionReason { get; set; }
}

/// <summary>
/// Transfers expert application details, CV metadata, and review audit fields for admin review.
/// </summary>
public class AdminExpertApplicationDto : ExpertDto
{
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsUserActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasCv { get; set; }
    public string? CvFileName { get; set; }
    public string? CvContentType { get; set; }
    public long? CvSizeBytes { get; set; }
    public DateTime? CvUploadedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByAdminId { get; set; }
}

/// <summary>
/// Transfers update User Status Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class UpdateUserStatusDto
{
    /// <summary>
    /// Gets or sets is Active, a value carried by this data transfer object.
    /// </summary>
    public bool IsActive { get; set; }
}

/// <summary>
/// Transfers create Report Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class CreateReportDto
{
    /// <summary>
    /// Gets or sets consultation Id, a value carried by this data transfer object.
    /// </summary>
    public Guid? ConsultationId { get; set; }
    /// <summary>
    /// Gets or sets review Id, a value carried by this data transfer object.
    /// </summary>
    public Guid? ReviewId { get; set; }
    /// <summary>
    /// Gets or sets reason, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Transfers report Action Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ReportActionDto
{
    /// <summary>
    /// Gets or sets status, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string Status { get; set; } = "Reviewed"; // Reviewed, Resolved, Dismissed
    /// <summary>
    /// Gets or sets admin Action Note, a value carried by this data transfer object.
    /// </summary>
    public string? AdminActionNote { get; set; }
}

/// <summary>
/// Transfers review Moderation Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ReviewModerationDto
{
    /// <summary>
    /// Gets or sets is Hidden, a value carried by this data transfer object.
    /// </summary>
    public bool IsHidden { get; set; }
    /// <summary>
    /// Gets or sets moderation Note, a value carried by this data transfer object.
    /// </summary>
    public string? ModerationNote { get; set; }
}

/// <summary>
/// Transfers report Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class ReportDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets reporter Email, a value carried by this data transfer object.
    /// </summary>
    public string ReporterEmail { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets consultation Id, a value carried by this data transfer object.
    /// </summary>
    public Guid? ConsultationId { get; set; }
    /// <summary>
    /// Gets or sets review Id, a value carried by this data transfer object.
    /// </summary>
    public Guid? ReviewId { get; set; }
    /// <summary>
    /// Gets or sets reason, a value carried by this data transfer object.
    /// </summary>
    public string Reason { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets status, a value carried by this data transfer object.
    /// </summary>
    public string Status { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets admin Action Note, a value carried by this data transfer object.
    /// </summary>
    public string? AdminActionNote { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Transfers notification Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class NotificationDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets type, a value carried by this data transfer object.
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets content, a value carried by this data transfer object.
    /// </summary>
    public string Content { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets is Read, a value carried by this data transfer object.
    /// </summary>
    public bool IsRead { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Transfers upsert Specialty Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class UpsertSpecialtyDto
{
    /// <summary>
    /// Gets or sets code, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name Ar, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(100)]
    public string NameAr { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name En, a value carried by this data transfer object.
    /// </summary>
    [Required, MaxLength(100)]
    public string NameEn { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets description, a value carried by this data transfer object.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
