using DAL.Enums.Experts;
using DAL.User;

namespace DAL.Entities;

/// <summary>Expert-specific profile attached to one Identity user.</summary>
public class ExpertProfile
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string Capabilities { get; set; } = string.Empty;
    public string ApplicationAnswer { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public ExpertApprovalStatus ApprovalStatus { get; set; } = ExpertApprovalStatus.Pending;
    public bool IsAvailable { get; set; } = true;
    public bool IsOnline { get; set; } = true;
    public decimal ConsultationPrice { get; set; }
    public string Currency { get; set; } = "EGP";
    public double Rating { get; set; }
    public int ConsultationCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? CvFileName { get; set; }
    public string? CvContentType { get; set; }
    public long? CvSizeBytes { get; set; }
    public string? CvStoragePath { get; set; }
    public DateTime? CvUploadedAt { get; set; }

    public string? ProofFileName { get; set; }
    public string? ProofContentType { get; set; }
    public long? ProofSizeBytes { get; set; }
    public string? ProofStoragePath { get; set; }

    public string? RejectionReason { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByAdminId { get; set; }

    public ICollection<ExpertSpecialty> ExpertSpecialties { get; set; } =
        new List<ExpertSpecialty>();
    public ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

/// <summary>Join record connecting an expert profile with one specialty.</summary>
public class ExpertSpecialty
{
    public int ExpertProfileId { get; set; }
    public ExpertProfile ExpertProfile { get; set; } = null!;

    public int SpecialtyId { get; set; }
    public Specialty Specialty { get; set; } = null!;
}
