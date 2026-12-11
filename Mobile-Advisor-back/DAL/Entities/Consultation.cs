using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.User;

namespace DAL.Entities;

/// <summary>Customer request and workflow record; related records hold attachments, messages, payments and outcome.</summary>
public class Consultation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CustomerId { get; set; } = string.Empty;
    public AppUser Customer { get; set; } = null!;

    public int? ExpertId { get; set; }
    public ExpertProfile? Expert { get; set; }

    public ConsultationType Type { get; set; }
    public string? Model { get; set; }
    public decimal? BudgetOrDesiredPrice { get; set; }
    public decimal? AskingPrice { get; set; }
    public string? Usage { get; set; }
    public string? Topic { get; set; }
    public DateTime? PaymentExpiresAt { get; set; }
    public string? ConditionDescription { get; set; }
    public string? Requirements { get; set; }
    public string? Question { get; set; }

    public decimal AgreedPrice { get; set; }
    public string Currency { get; set; } = "EGP";
    public bool CustomerPriceApproved { get; set; }
    public ConsultationStatus Status { get; set; } = ConsultationStatus.PendingExpertReview;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ConsultationAttachment> Attachments { get; set; } =
        new List<ConsultationAttachment>();
    public ExpertRecommendation? Recommendation { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public Review? Review { get; set; }
}
