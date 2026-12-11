namespace DAL.Enums.Payments;

/// <summary>
/// Defines the supported payment Status values used to represent this part of the application state.
/// </summary>
public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed,
    RefundRequested,
    Refunded,
}
