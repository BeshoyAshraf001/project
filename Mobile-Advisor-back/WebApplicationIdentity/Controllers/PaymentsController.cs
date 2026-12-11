using System.Security.Claims;
using BLL.DTOs.Payments;
using BLL.Services.MobileAdvisor;
using BLL.Services.Payments;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.Enums.Payments;
using DAL.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WebApplicationIdentity.Hubs;

namespace WebApplicationIdentity.Controllers;
/// <summary>
/// Exposes HTTP endpoints for payments operations and delegates business work to application services.
/// </summary>
[Route("api/v1/payments")]
public class PaymentsController(
    IPaymobService paymobService,
    IConsultationService consultationService,
    AppDbContext dbContext,
    IConfiguration configuration,
    IHubContext<ConsultationChatHub> chatHubContext,
    ILogger<PaymentsController> logger
) : BaseApiController
{
    /// <summary>
    /// Creates a Paymob payment session for the supplied payment request.
    /// </summary>
    [HttpPost("create")]
    [Authorize(Roles = AppRolesExtensions.Admin)]
    public async Task<IActionResult> CreatePayment(
        [FromBody] PaymentRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await paymobService.CreatePaymentAsync(request, cancellationToken);
        return HandleResult(result);
    }
    /// <summary>
    /// Starts Paymob checkout for an eligible consultation after verifying its payment state and customer access.
    /// </summary>
    [HttpPost("checkout")]
    [Authorize]
    public async Task<IActionResult> Checkout(
        [FromBody] PaymobConsultationCheckoutDto request,
        CancellationToken cancellationToken
    )
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var isAdmin = User.IsInRole(AppRolesExtensions.Admin);
        var consultationResult = await consultationService.GetConsultationAsync(
            request.ConsultationId,
            userId,
            isAdmin
        );
        if (!consultationResult.IsSuccess || consultationResult.Data is null)
        {
            return HandleResult(consultationResult);
        }

        var consultation = consultationResult.Data;
        if (
            consultation.AgreedPrice.Amount <= 0
            || !consultation.CustomerPriceApproved
            || consultation.Status is not ("AwaitingPayment" or "PaymentFailed")
        )
        {
            return BadRequest(new { message = "Consultation does not require payment." });
        }

        var entity = await dbContext
            .Consultations.Include(c => c.Payments)
            .FirstOrDefaultAsync(
                c => c.Id == request.ConsultationId && c.CustomerId == userId,
                cancellationToken
            );
        if (
            entity is null
            || !entity.CustomerPriceApproved
            || entity.Status
                is not (ConsultationStatus.AwaitingPayment or ConsultationStatus.PaymentFailed)
        )
            return BadRequest(new { message = "Consultation is not ready for payment." });

        var expirationSeconds = configuration.GetValue<int?>("PaymobSettings:ExpirationSeconds") ?? 3600;
        var sessionLifetime = Math.Max(60, expirationSeconds);
        var expirationCutoff = DateTime.UtcNow.AddSeconds(-sessionLifetime);
        var expiredAttempts = entity.Payments
            .Where(payment => !payment.IsMock && payment.Status == PaymentStatus.Pending && payment.CreatedAt <= expirationCutoff)
            .ToList();
        foreach (var expiredAttempt in expiredAttempts)
        {
            expiredAttempt.Status = PaymentStatus.Failed;
            expiredAttempt.CompletedAt = DateTime.UtcNow;
            expiredAttempt.FailureReason = "Paymob checkout session expired.";
            expiredAttempt.CheckoutUrl = null;
        }
        if (expiredAttempts.Count > 0)
        {
            entity.PaymentExpiresAt = null;
            entity.Status = entity.Payments.Any(payment => payment.Status == PaymentStatus.Succeeded)
                ? ConsultationStatus.InProgress
                : ConsultationStatus.PaymentFailed;
            entity.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        if (entity.Status == ConsultationStatus.InProgress)
            return Conflict(new { message = "This consultation has already been paid." });

        var paymentRequest = new PaymentRequestDto
        {
            Amount = consultation.AgreedPrice.Amount,
            Currency = string.IsNullOrWhiteSpace(consultation.AgreedPrice.Currency)
                ? "EGP"
                : consultation.AgreedPrice.Currency,
            MerchantOrderId = request.ConsultationId.ToString(),
            BillingData = request.BillingData
                ?? new BillingDataDto
                {
                    FirstName = User.FindFirstValue(ClaimTypes.GivenName)
                        ?? User.Identity?.Name
                        ?? "Customer",
                    LastName = User.FindFirstValue(ClaimTypes.Surname) ?? "User",
                    Email = User.FindFirstValue(ClaimTypes.Email) ?? "customer@mobileadvisor.local",
                    PhoneNumber = User.FindFirstValue(ClaimTypes.MobilePhone) ?? "01000000000",
                },
        };

        var pendingAttempt = entity.Payments
            .Where(payment => !payment.IsMock && payment.Status == PaymentStatus.Pending)
            .OrderByDescending(payment => payment.CreatedAt)
            .FirstOrDefault();
        if (pendingAttempt is not null)
        {
            if (!string.IsNullOrWhiteSpace(pendingAttempt.CheckoutUrl))
            {
                entity.PaymentExpiresAt = pendingAttempt.CreatedAt.AddSeconds(sessionLifetime);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Ok(new
                {
                    orderId = pendingAttempt.TransactionReference.Replace("PAYMOB-", string.Empty),
                    paymentUrl = pendingAttempt.CheckoutUrl,
                });
            }

            // Older pending rows did not persist the iframe URL. Reissue a payment key for
            // the same Paymob order so the customer can resume without creating another order.
            var orderReference = pendingAttempt.TransactionReference;
            if (
                !orderReference.StartsWith("PAYMOB-", StringComparison.Ordinal)
                || !long.TryParse(orderReference["PAYMOB-".Length..], out var existingOrderId)
            )
                return Conflict(new { message = "The pending payment session cannot be resumed." });

            var resumed = await paymobService.ResumePaymentAsync(
                existingOrderId,
                paymentRequest,
                cancellationToken
            );
            if (!resumed.IsSuccess || resumed.Data is null)
                return HandleResult(resumed);

            pendingAttempt.CheckoutUrl = resumed.Data.PaymentUrl;
            entity.PaymentExpiresAt = DateTime.UtcNow.AddSeconds(sessionLifetime);
            await dbContext.SaveChangesAsync(cancellationToken);
            return HandleResult(resumed);
        }

        var result = await paymobService.CreatePaymentAsync(paymentRequest, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
            return HandleResult(result);

        if (
            entity is null
            || !entity.CustomerPriceApproved
            || entity.Status
                is not (ConsultationStatus.AwaitingPayment or ConsultationStatus.PaymentFailed)
        )
            return BadRequest(new { message = "Consultation is not ready for payment." });

        entity.Status = ConsultationStatus.AwaitingPayment;
        entity.PaymentExpiresAt = DateTime.UtcNow.AddSeconds(sessionLifetime);
        dbContext.Payments.Add(
            new Payment
            {
                ConsultationId = entity.Id,
                Amount = entity.AgreedPrice,
                Currency = entity.Currency,
                Status = PaymentStatus.Pending,
                IsMock = false,
                TransactionReference = $"PAYMOB-{result.Data.OrderId}",
                CheckoutUrl = result.Data.PaymentUrl,
            }
        );
        await dbContext.SaveChangesAsync(cancellationToken);
        return HandleResult(result);
    }
    /// <summary>
    /// Executes the webhook operation for payments Controller.
    /// </summary>
    [HttpGet("webhook")]
    [AllowAnonymous]
    public IActionResult WebhookHealth() => Ok(new
    {
        available = true,
        endpoint = "Paymob transaction webhook",
    });

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(
        [FromBody] PaymobWebhookPayload payload,
        [FromQuery] string hmac
    )
    {
        if (payload?.Obj is null || string.IsNullOrWhiteSpace(hmac))
        {
            logger.LogWarning("Paymob webhook rejected because its transaction object or HMAC query parameter was missing.");
            return BadRequest(new { message = "Invalid webhook payload or missing HMAC." });
        }

        if (!paymobService.VerifyHmac(payload.Obj, hmac))
        {
            logger.LogWarning(
                "Paymob webhook HMAC validation failed for transaction {TransactionId} and order {OrderId}.",
                payload.Obj.Id,
                payload.Obj.Order?.Id
            );
            return Unauthorized(new { message = "Invalid HMAC signature." });
        }

        var transaction = payload.Obj;
        var expectedIntegrationId = configuration.GetValue<int>("PaymobSettings:IntegrationId");
        if (transaction.IntegrationId != expectedIntegrationId)
        {
            logger.LogWarning(
                "Paymob webhook integration mismatch for order {OrderId}. Received integration {ReceivedIntegrationId}; configured integration {ConfiguredIntegrationId}.",
                transaction.Order?.Id,
                transaction.IntegrationId,
                expectedIntegrationId
            );
            return Unauthorized(new { message = "Unexpected Paymob integration." });
        }

        var merchantOrderId = transaction.Order?.MerchantOrderId;
        if (transaction.Order is null)
            return BadRequest(
                new { message = "Callback is missing a Paymob order reference." }
            );

        var consultationId = await FindMatchingPaymobPaymentAsync(
            transaction.Order.Id,
            transaction.AmountCents,
            transaction.Currency,
            transaction.ParentTransaction
        );
        if (
            consultationId is null
            || (
                Guid.TryParse(merchantOrderId, out var declaredConsultationId)
                && declaredConsultationId != consultationId.Value
            )
        )
        {
            logger.LogWarning(
                "Paymob transaction {TransactionId} for order {OrderId} did not match a pending local payment. Amount cents: {AmountCents}; currency: {Currency}.",
                transaction.Id,
                transaction.Order.Id,
                transaction.AmountCents,
                transaction.Currency
            );
            return NotFound(
                new { message = "Pending payment was not found or did not match the transaction." }
            );
        }

        var applied = await ApplyPaymobResultAsync(
            consultationId.Value,
            transaction
        );
        if (!applied)
        {
            logger.LogWarning(
                "Paymob transaction {TransactionId} for order {OrderId} could not be applied to consultation {ConsultationId}.",
                transaction.Id,
                transaction.Order.Id,
                consultationId.Value
            );
            return NotFound(
                new { message = "Pending payment was not found or did not match the transaction." }
            );
        }

        logger.LogInformation(
            "Paymob callback accepted for consultation {ConsultationId}, transaction {TransactionId}, order {OrderId}. Success: {Success}; pending: {Pending}.",
            consultationId.Value,
            transaction.Id,
            transaction.Order.Id,
            transaction.Success,
            transaction.Pending
        );

        if (!transaction.Pending)
        {
            await NotifyConsultationStatusAsync(consultationId.Value);
        }

        return Ok(
            new
            {
                received = true,
                transactionId = payload.Obj.Id,
                orderId = payload.Obj.Order?.Id,
                success = payload.Obj.Success,
                pending = payload.Obj.Pending,
            }
        );
    }
    /// <summary>
    /// Executes the callback operation for payments Controller.
    /// </summary>
    [HttpGet("callback")]
    [AllowAnonymous]
    // make pramters in a dto model
    public async Task<IActionResult> Callback(
        [FromQuery] long id,
        [FromQuery] bool success,
        [FromQuery] bool pending,
        [FromQuery] long order,
        [FromQuery] string? hmac
    )
    {
        if (string.IsNullOrWhiteSpace(hmac))
        {
            return BadRequest(new { message = "Missing HMAC signature." });
        }
        
        var query = Request.Query;
        var transaction = new PaymobTransactionObj
        {
            Id = id,
            Success = success,
            Pending = pending,
            AmountCents = long.TryParse(query["amount_cents"], out var amountCents)
                ? amountCents
                : 0,
            CreatedAt = query["created_at"].ToString(),
            Currency = query["currency"].ToString(),
            ErrorOccured = bool.TryParse(query["error_occured"], out var err) && err,
            HasParentTransaction =
                bool.TryParse(query["has_parent_transaction"], out var hasParent) && hasParent,
            IntegrationId = int.TryParse(query["integration_id"], out var integrationId)
                ? integrationId
                : 0,
            Is3dSecure = bool.TryParse(query["is_3d_secure"], out var is3ds) && is3ds,
            IsAuth = bool.TryParse(query["is_auth"], out var isAuth) && isAuth,
            IsCapture = bool.TryParse(query["is_capture"], out var isCapture) && isCapture,
            IsRefunded = bool.TryParse(query["is_refunded"], out var isRefunded) && isRefunded,
            IsStandalonePayment =
                bool.TryParse(query["is_standalone_payment"], out var isStandalone) && isStandalone,
            IsVoided = bool.TryParse(query["is_voided"], out var isVoided) && isVoided,
            Order = new PaymobOrderObj { Id = order },
            Owner = long.TryParse(query["owner"], out var owner) ? owner : 0,
            SourceData = new PaymobSourceDataObj
            {
                Pan = query["source_data.pan"].ToString(),
                SubType = query["source_data.sub_type"].ToString(),
                Type = query["source_data.type"].ToString(),
            },
        };

        if (!paymobService.VerifyHmac(transaction, hmac))
        {
            return Unauthorized(new { message = "Invalid HMAC signature." });
        }

        if (transaction.IntegrationId != configuration.GetValue<int>("PaymobSettings:IntegrationId"))
            return Unauthorized(new { message = "Unexpected Paymob integration." });

        var frontendUrl = (configuration["FrontendUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var merchantOrderId = query["merchant_order_id"].ToString();
        var consultationId = await FindMatchingPaymobPaymentAsync(
            order,
            amountCents,
            transaction.Currency
        );
        if (
            consultationId is null
            || (
                Guid.TryParse(merchantOrderId, out var declaredConsultationId)
                && declaredConsultationId != consultationId.Value
            )
        )
            return BadRequest(
                new { message = "Callback did not match a known Paymob payment." }
            );

        // This browser redirect is for user experience only. The signed server-to-server
        // webhook is the source of truth for persisted payment and consultation state.
        var paymentStatus = success && !pending ? "success" : (pending ? "pending" : "failed");
        var redirectUrl =
            $"{frontendUrl}/home?payment={paymentStatus}&success={success.ToString().ToLowerInvariant()}&transactionId={id}&orderId={order}";
        redirectUrl += $"&consultationId={consultationId.Value}";

        return Redirect(redirectUrl);
    }

    /// <summary>
    /// Executes the apply Paymob Result Async operation for payments Controller.
    /// </summary>
    private async Task<bool> ApplyPaymobResultAsync(Guid consultationId, PaymobTransactionObj transaction)
    {
        var orderId = transaction.Order?.Id ?? 0;
        var payment = await dbContext
            .Payments.Include(p => p.Consultation)
                .ThenInclude(consultation => consultation.Payments)
            .FirstOrDefaultAsync(p =>
                p.ConsultationId == consultationId
                && (p.TransactionReference == $"PAYMOB-{orderId}"
                    || (transaction.ParentTransaction.HasValue
                        && p.ProviderTransactionId == transaction.ParentTransaction.Value.ToString()))
                && !p.IsMock
            );
        if (
            payment is null
            || transaction.AmountCents <= 0
            || transaction.AmountCents > payment.Amount * 100m
            || (!transaction.HasParentTransaction && transaction.AmountCents != payment.Amount * 100m)
            || !string.Equals(payment.Currency, transaction.Currency, StringComparison.OrdinalIgnoreCase)
        )
            return false;
        if (transaction.IsRefunded)
        {
            payment.Status = PaymentStatus.Refunded;
            payment.CompletedAt = DateTime.UtcNow;
            payment.FailureReason = null;
            payment.CheckoutUrl = null;
            await dbContext.SaveChangesAsync();
            return true;
        }
        if (payment.Status == PaymentStatus.RefundRequested
            && (transaction.HasParentTransaction || transaction.ParentTransaction.HasValue))
        {
            if (transaction.Pending) return true;
            payment.Status = PaymentStatus.Succeeded;
            await dbContext.SaveChangesAsync();
            return true;
        }
        if (transaction.Pending)
            return true;
        if (payment.Status != PaymentStatus.Pending)
            return payment.Status == (transaction.Success ? PaymentStatus.Succeeded : PaymentStatus.Failed);

        payment.Status = transaction.Success ? PaymentStatus.Succeeded : PaymentStatus.Failed;
        if (transaction.Success && transaction.Id > 0)
            payment.ProviderTransactionId = transaction.Id.ToString();
        payment.CompletedAt = DateTime.UtcNow;
        payment.FailureReason = transaction.Success ? null : "Paymob payment failed.";
        payment.CheckoutUrl = null;
        payment.Consultation.Status = payment.Consultation.Payments.Any(p =>
            p.Status == PaymentStatus.Succeeded
        )
            ? ConsultationStatus.InProgress
            : transaction.Success ? ConsultationStatus.InProgress : ConsultationStatus.PaymentFailed;
        payment.Consultation.UpdatedAt = DateTime.UtcNow;
        payment.Consultation.PaymentExpiresAt = null;
        await dbContext.SaveChangesAsync();
        return true;
    }

    private async Task<Guid?> FindMatchingPaymobPaymentAsync(
        long orderId,
        long amountCents,
        string currency,
        long? parentTransactionId = null
    )
    {
        var payment = await dbContext.Payments.AsNoTracking().FirstOrDefaultAsync(p =>
            (p.TransactionReference == $"PAYMOB-{orderId}"
                || (parentTransactionId.HasValue && p.ProviderTransactionId == parentTransactionId.Value.ToString()))
            && !p.IsMock
        );

        return payment is not null
                && amountCents > 0
                && amountCents <= payment.Amount * 100m
                && (parentTransactionId.HasValue || payment.Amount * 100m == amountCents)
                && string.Equals(payment.Currency, currency, StringComparison.OrdinalIgnoreCase)
            ? payment.ConsultationId
            : null;
    }

    private async Task NotifyConsultationStatusAsync(Guid consultationId)
    {
        var state = await dbContext.Consultations
            .AsNoTracking()
            .Where(consultation => consultation.Id == consultationId)
            .Select(consultation => new
            {
                consultation.CustomerId,
                ExpertUserId = consultation.Expert == null ? null : consultation.Expert.UserId,
                HasExpert = consultation.ExpertId.HasValue,
                consultation.Status,
                consultation.UpdatedAt,
                PaymentStatus = consultation.Payments
                    .OrderByDescending(payment => payment.CreatedAt)
                    .Select(payment => (PaymentStatus?)payment.Status)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync();

        if (state is null)
            return;

        var update = new
        {
            consultationId,
            status = state.Status switch
            {
                ConsultationStatus.PendingExpertReview when state.HasExpert => "بانتظار رد الخبير",
                ConsultationStatus.PendingExpertReview => "بانتظار اختيار خبير",
                ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment
                    or ConsultationStatus.PaymentFailed or ConsultationStatus.ReadyToStart => "بانتظار دفع العميل",
                ConsultationStatus.InProgress => "نشطة",
                ConsultationStatus.AwaitingCustomerCompletion => "بانتظار تأكيد العميل",
                ConsultationStatus.Completed => "مكتملة",
                ConsultationStatus.Rejected => "مرفوضة",
                ConsultationStatus.Cancelled => "ملغاة",
                _ => state.Status.ToString(),
            },
            paymentStatus = state.PaymentStatus switch
            {
                PaymentStatus.Succeeded => "paid",
                PaymentStatus.Pending => "pending",
                PaymentStatus.Failed => "failed",
                PaymentStatus.RefundRequested => "refund_requested",
                PaymentStatus.Refunded => "refunded",
                _ => "unpaid",
            },
            lastActivityAt = state.UpdatedAt,
            acceptedAt = state.Status is ConsultationStatus.AwaitingCustomerApproval or ConsultationStatus.AwaitingPayment
                or ConsultationStatus.PaymentFailed or ConsultationStatus.InProgress
                or ConsultationStatus.AwaitingCustomerCompletion or ConsultationStatus.Completed
                    ? state.UpdatedAt : (DateTime?)null,
        };
        var participantUserIds = new[] { state.CustomerId, state.ExpertUserId }
            .OfType<string>()
            .Where(participantId => !string.IsNullOrWhiteSpace(participantId))
            .Distinct(StringComparer.Ordinal);

        foreach (var participantUserId in participantUserIds)
        {
            await chatHubContext.Clients
                .Group(ConsultationChatHub.GetUserGroupName(participantUserId))
                .SendAsync("ConsultationStatusChanged", update);
        }
        await chatHubContext.Clients
            .Group(ConsultationChatHub.AdminsGroupName)
            .SendAsync("AdminDashboardUpdated", new { reason = "payment_updated", timestamp = DateTimeOffset.UtcNow });
    }
}
