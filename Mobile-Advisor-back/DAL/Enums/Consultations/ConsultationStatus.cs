namespace DAL.Enums.Consultations;

/// <summary>
/// Defines the supported consultation Status values used to represent this part of the application state.
/// </summary>
public enum ConsultationStatus
{
    PendingExpertReview,
    AwaitingCustomerApproval,
    AwaitingPayment,
    InProgress,
    ReadyToStart,
    Completed,
    Rejected,
    Cancelled,
    PaymentFailed,
    AwaitingCustomerCompletion,
}
