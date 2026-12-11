using DAL.Enums.Payments;

namespace DAL.Entities;

/// <summary>
/// Represents the payment domain data persisted by the application, including its state and relationships.
/// </summary>
public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsultationId { get; set; }
    public Consultation Consultation { get; set; } = null!;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EGP";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public bool IsMock { get; set; } = true;

    public string TransactionReference { get; set; } = string.Empty;
    public string? ProviderTransactionId { get; set; }
    public string? CheckoutUrl { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
