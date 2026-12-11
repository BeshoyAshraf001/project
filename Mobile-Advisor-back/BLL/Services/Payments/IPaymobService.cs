using BLL.Common;
using BLL.DTOs.Payments;

namespace BLL.Services.Payments;

/// <summary>
/// Defines or implements the application operations for iPaymob Service, coordinating validation, business rules, and data access.
/// </summary>
public interface IPaymobService
{
    bool IsConfigured { get; }
    Task<ServiceResponse<PaymentResponseDto>> CreatePaymentAsync(
        PaymentRequestDto request,
        CancellationToken cancellationToken = default);
    Task<ServiceResponse<PaymentResponseDto>> ResumePaymentAsync(
        long orderId,
        PaymentRequestDto request,
        CancellationToken cancellationToken = default);
    Task<ServiceResponse<PaymobRefundResponseDto>> RefundAsync(
        long transactionId,
        long amountCents,
        CancellationToken cancellationToken = default);
    bool VerifyHmac(PaymobTransactionObj transaction, string receivedHmac);
}
