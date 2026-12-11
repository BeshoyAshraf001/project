using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using BLL.Common;
using BLL.DTOs.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace BLL.Services.Payments;

/// <summary>
/// Defines or implements the application operations for paymob Service, coordinating validation, business rules, and data access.
/// </summary>
public class PaymobService(HttpClient httpClient, IOptions<PaymobSettings> settings)
    : IPaymobService
{
    private readonly PaymobSettings _settings = settings.Value;

    /// <summary>
    /// check if paymob settings are configured properly as part of the paymob Service workflow.
    /// </summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_settings.ApiKey)
        && _settings.IntegrationId > 0
        && _settings.IframeId > 0
        && !string.IsNullOrWhiteSpace(_settings.HmacSecret)
        && Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out _)
        && Uri.TryCreate(_settings.IframeBaseUrl, UriKind.Absolute, out _);

    /// <summary>
    /// Creates a payment request for async as part of the paymob Service workflow.
    /// </summary>
    public async Task<ServiceResponse<PaymentResponseDto>> CreatePaymentAsync(
        PaymentRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (!IsConfigured)
        {
            return ServiceResponse<PaymentResponseDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.PaymobSettingsAreNotConfigured
            );
        }

        try
        {
            var baseUrl = _settings.BaseUrl.TrimEnd('/');
            var amountCents = (long)
                Math.Round(request.Amount * 100m, MidpointRounding.AwayFromZero);

            var authToken = await GetAuthTokenAsync(baseUrl, cancellationToken);
            if (string.IsNullOrEmpty(authToken))
            {
                return ServiceResponse<PaymentResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    ServiceResponseMessages.FailedToAuthenticateWithPaymob
                );
            }

            var orderId = await CreateOrderAsync(
                baseUrl,
                authToken,
                amountCents,
                request.Currency,
                request.MerchantOrderId,
                cancellationToken
            );
            if (orderId <= 0)
            {
                return ServiceResponse<PaymentResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    ServiceResponseMessages.FailedToRegisterOrderWithPaymob
                );
            }

            var paymentToken = await GetPaymentKeyAsync(
                baseUrl,
                authToken,
                orderId,
                amountCents,
                request,
                cancellationToken
            );
            if (string.IsNullOrEmpty(paymentToken))
            {
                return ServiceResponse<PaymentResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    ServiceResponseMessages.FailedToGeneratePaymentKeyFromPaymob
                );
            }

            var paymentUrl =
                $"{_settings.IframeBaseUrl.TrimEnd('/')}/{_settings.IframeId}?payment_token={Uri.EscapeDataString(paymentToken)}";

            return ServiceResponse<PaymentResponseDto>.Success(
                new PaymentResponseDto
                {
                    OrderId = orderId,
                    PaymentToken = paymentToken,
                    PaymentUrl = paymentUrl,
                }
            );
        }
        catch (Exception)
        {
            return ServiceResponse<PaymentResponseDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.AnUnexpectedErrorOccurredWhileInitiatingPayment
            );
        }
    }

    public async Task<ServiceResponse<PaymentResponseDto>> ResumePaymentAsync(
        long orderId,
        PaymentRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (!IsConfigured)
        {
            return ServiceResponse<PaymentResponseDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.PaymobSettingsAreNotConfigured
            );
        }

        if (orderId <= 0)
        {
            return ServiceResponse<PaymentResponseDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.FailedToRegisterOrderWithPaymob
            );
        }

        try
        {
            var baseUrl = _settings.BaseUrl.TrimEnd('/');
            var amountCents = (long)Math.Round(
                request.Amount * 100m,
                MidpointRounding.AwayFromZero
            );
            var authToken = await GetAuthTokenAsync(baseUrl, cancellationToken);
            if (string.IsNullOrEmpty(authToken))
            {
                return ServiceResponse<PaymentResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    ServiceResponseMessages.FailedToAuthenticateWithPaymob
                );
            }

            var paymentToken = await GetPaymentKeyAsync(
                baseUrl,
                authToken,
                orderId,
                amountCents,
                request,
                cancellationToken
            );
            if (string.IsNullOrEmpty(paymentToken))
            {
                return ServiceResponse<PaymentResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    ServiceResponseMessages.FailedToGeneratePaymentKeyFromPaymob
                );
            }

            var paymentUrl =
                $"{_settings.IframeBaseUrl.TrimEnd('/')}/{_settings.IframeId}?payment_token={Uri.EscapeDataString(paymentToken)}";
            return ServiceResponse<PaymentResponseDto>.Success(
                new PaymentResponseDto
                {
                    OrderId = orderId,
                    PaymentToken = paymentToken,
                    PaymentUrl = paymentUrl,
                }
            );
        }
        catch (Exception)
        {
            return ServiceResponse<PaymentResponseDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.AnUnexpectedErrorOccurredWhileInitiatingPayment
            );
        }
    }

    public async Task<ServiceResponse<PaymobRefundResponseDto>> RefundAsync(
        long transactionId,
        long amountCents,
        CancellationToken cancellationToken = default
    )
    {
        if (!IsConfigured)
            return ServiceResponse<PaymobRefundResponseDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                ServiceResponseMessages.PaymobSettingsAreNotConfigured
            );
        if (transactionId <= 0 || amountCents <= 0)
            return ServiceResponse<PaymobRefundResponseDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                "A valid successful transaction and refund amount are required."
            );

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_settings.BaseUrl.TrimEnd('/')}/acceptance/void_refund/refund"
        );
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Token",
            _settings.ApiKey
        );
        request.Content = System.Net.Http.Json.JsonContent.Create(new
        {
            transaction_id = transactionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            amount_cents = amountCents.ToString(System.Globalization.CultureInfo.InvariantCulture),
        });

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return ServiceResponse<PaymobRefundResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    "Paymob rejected the refund request. Check the payment state and merchant balance."
                );
            var result = await response.Content.ReadFromJsonAsync<PaymobRefundApiResponse>(cancellationToken);
            if (result is null || result.Id <= 0 || (!result.Success && !result.Pending))
                return ServiceResponse<PaymobRefundResponseDto>.Failure(
                    ServiceResponseStatusCodes.BadGateway,
                    "Paymob did not confirm the refund request."
                );
            return ServiceResponse<PaymobRefundResponseDto>.Success(new PaymobRefundResponseDto
            {
                TransactionId = result.Id,
                Pending = result.Pending,
                Success = result.Success,
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return ServiceResponse<PaymobRefundResponseDto>.Failure(
                ServiceResponseStatusCodes.BadGateway,
                "Paymob could not be reached to request the refund."
            );
        }
    }

    /// <summary>
    /// Executes the verify Hmac operation for paymob Service.
    /// </summary>
    public bool VerifyHmac(PaymobTransactionObj transaction, string receivedHmac)
    {
        if (
            string.IsNullOrWhiteSpace(_settings.HmacSecret)
            || string.IsNullOrWhiteSpace(receivedHmac)
        )
            return false;

        var concatenated = string.Concat(
            transaction.AmountCents,
            transaction.CreatedAt,
            transaction.Currency,
            BoolToLower(transaction.ErrorOccured),
            BoolToLower(transaction.HasParentTransaction),
            transaction.Id,
            transaction.IntegrationId,
            BoolToLower(transaction.Is3dSecure),
            BoolToLower(transaction.IsAuth),
            BoolToLower(transaction.IsCapture),
            BoolToLower(transaction.IsRefunded),
            BoolToLower(transaction.IsStandalonePayment),
            BoolToLower(transaction.IsVoided),
            transaction.Order?.Id ?? 0,
            transaction.Owner,
            BoolToLower(transaction.Pending),
            transaction.SourceData?.Pan ?? string.Empty,
            transaction.SourceData?.SubType ?? string.Empty,
            transaction.SourceData?.Type ?? string.Empty,
            BoolToLower(transaction.Success)
        );

        var keyBytes = Encoding.UTF8.GetBytes(_settings.HmacSecret);
        var dataBytes = Encoding.UTF8.GetBytes(concatenated);

        using var hmac = new HMACSHA512(keyBytes);
        var hashBytes = hmac.ComputeHash(dataBytes);
        var computedHex = Convert.ToHexStringLower(hashBytes);

        return string.Equals(computedHex, receivedHmac, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Executes the bool To Lower operation for paymob Service.
    /// </summary>
    private static string BoolToLower(bool value) => value ? "true" : "false";

    /// <summary>
    /// Returns auth Token Async as part of the paymob Service workflow.
    /// </summary>
    private async Task<string?> GetAuthTokenAsync(
        string baseUrl,
        CancellationToken cancellationToken
    )
    {
        var response = await httpClient.PostAsJsonAsync(
            $"{baseUrl}/auth/tokens",
            new { api_key = _settings.ApiKey },
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<PaymobAuthResponse>(
            cancellationToken
        );
        return result?.Token;
    }

    /// <summary>
    /// Creates a new order in the Paymob system.
    /// </summary>
    /// <param name="baseUrl"></param>
    /// <param name="authToken"></param>
    /// <param name="amountCents"></param>
    /// <param name="currency"></param>
    /// <param name="merchantOrderId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <summary>
    /// Creates order Async as part of the paymob Service workflow.
    /// </summary>
    private async Task<long> CreateOrderAsync(
        string baseUrl,
        string authToken,
        long amountCents,
        string currency,
        string? merchantOrderId,
        CancellationToken cancellationToken
    )
    {
        var payload = new
        {
            auth_token = authToken,
            delivery_needed = "false",
            amount_cents = amountCents,
            currency = currency.ToUpperInvariant(),
            merchant_order_id = merchantOrderId,
            items = Array.Empty<object>(),
        };

        var response = await httpClient.PostAsJsonAsync(
            $"{baseUrl}/ecommerce/orders",
            payload,
            cancellationToken
        );
        if (!response.IsSuccessStatusCode)
        {
            return 0;
        }

        var result = await response.Content.ReadFromJsonAsync<PaymobOrderResponse>(
            cancellationToken
        );
        return result?.Id ?? 0;
    }

    /// <summary>
    /// Returns payment Key Async as part of the paymob Service workflow.
    /// </summary>
    private async Task<string?> GetPaymentKeyAsync(
        string baseUrl,
        string authToken,
        long orderId,
        long amountCents,
        PaymentRequestDto request,
        CancellationToken cancellationToken
    )
    {
        var billing = request.BillingData;
        var payload = new
        {
            auth_token = authToken,
            amount_cents = amountCents,
            expiration = _settings.ExpirationSeconds,
            order_id = orderId,
            currency = request.Currency.ToUpperInvariant(),
            integration_id = _settings.IntegrationId,
            notification_url = _settings.NotificationUrl,
            redirection_url = _settings.RedirectionUrl,
            billing_data = new
            {
                first_name = billing.FirstName,
                last_name = billing.LastName,
                email = billing.Email,
                phone_number = billing.PhoneNumber,
                street = billing.Street,
                building = billing.Building,
                floor = billing.Floor,
                apartment = billing.Apartment,
                city = billing.City,
                country = billing.Country,
            },
        };

        var response = await httpClient.PostAsJsonAsync(
            $"{baseUrl}/acceptance/payment_keys",
            payload,
            cancellationToken
        );
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var result = await response.Content.ReadFromJsonAsync<PaymobPaymentKeyResponse>(
            cancellationToken
        );
        return result?.Token;
    }

    /// <summary>
    /// this class contain Token Property only
    /// </summary>
    private sealed class PaymobAuthResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// Defines or implements the application operations for paymob Order Response, coordinating validation, business rules, and data access.
    /// </summary>
    private sealed class PaymobOrderResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }
    }

    /// <summary>
    /// Defines or implements the application operations for paymob Payment Key Response, coordinating validation, business rules, and data access.
    /// </summary>
    private sealed class PaymobPaymentKeyResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;
    }

    private sealed class PaymobRefundApiResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }
        [JsonPropertyName("pending")]
        public bool Pending { get; set; }
        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }
}
