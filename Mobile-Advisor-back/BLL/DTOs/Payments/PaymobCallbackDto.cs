using System.Text.Json.Serialization;

namespace BLL.DTOs.Payments;

/// <summary>
/// Transfers paymob Consultation Checkout Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobConsultationCheckoutDto
{
    /// <summary>
    /// Gets or sets consultation Id, a value carried by this data transfer object.
    /// </summary>
    public Guid ConsultationId { get; set; }
    /// <summary>
    /// Gets or sets billing Data, a value carried by this data transfer object.
    /// </summary>
    public BillingDataDto? BillingData { get; set; }
}

/// <summary>
/// Transfers paymob Webhook Payload data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobWebhookPayload
{
    /// <summary>
    /// Gets or sets type, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets obj, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("obj")]
    public PaymobTransactionObj? Obj { get; set; }
}

/// <summary>
/// Transfers paymob Transaction Obj data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobTransactionObj
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("id")]
    public long Id { get; set; }
    /// <summary>
    /// Gets or sets pending, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("pending")]
    public bool Pending { get; set; }
    /// <summary>
    /// Gets or sets amount Cents, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("amount_cents")]
    public long AmountCents { get; set; }
    /// <summary>
    /// Gets or sets success, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    /// <summary>
    /// Gets or sets is Auth, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_auth")]
    public bool IsAuth { get; set; }
    /// <summary>
    /// Gets or sets is Capture, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_capture")]
    public bool IsCapture { get; set; }
    /// <summary>
    /// Gets or sets is Standalone Payment, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_standalone_payment")]
    public bool IsStandalonePayment { get; set; }
    /// <summary>
    /// Gets or sets is Voided, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_voided")]
    public bool IsVoided { get; set; }
    /// <summary>
    /// Gets or sets is Refunded, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_refunded")]
    public bool IsRefunded { get; set; }
    /// <summary>
    /// Gets or sets is3d Secure, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("is_3d_secure")]
    public bool Is3dSecure { get; set; }
    /// <summary>
    /// Gets or sets integration Id, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("integration_id")]
    public int IntegrationId { get; set; }
    /// <summary>
    /// Gets or sets has Parent Transaction, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("has_parent_transaction")]
    public bool HasParentTransaction { get; set; }
    /// <summary>
    /// Gets or sets order, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("order")]
    public PaymobOrderObj? Order { get; set; }
    [JsonPropertyName("parent_transaction")]
    public long? ParentTransaction { get; set; }
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets currency, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets source Data, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("source_data")]
    public PaymobSourceDataObj? SourceData { get; set; }
    /// <summary>
    /// Gets or sets error Occured, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("error_occured")]
    public bool ErrorOccured { get; set; }
    /// <summary>
    /// Gets or sets owner, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("owner")]
    public long Owner { get; set; }
    /// <summary>
    /// Gets or sets data, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("data")]
    public PaymobTransactionDataObj? Data { get; set; }
}

/// <summary>
/// Transfers paymob Order Obj data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobOrderObj
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("id")]
    public long Id { get; set; }
    /// <summary>
    /// Gets or sets merchant Order Id, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("merchant_order_id")]
    public string? MerchantOrderId { get; set; }
}

/// <summary>
/// Transfers paymob Source Data Obj data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobSourceDataObj
{
    /// <summary>
    /// Gets or sets type, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets pan, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("pan")]
    public string Pan { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets sub Type, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("sub_type")]
    public string SubType { get; set; } = string.Empty;
}

/// <summary>
/// Transfers paymob Transaction Data Obj data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobTransactionDataObj
{
    /// <summary>
    /// Gets or sets message, a value carried by this data transfer object.
    /// </summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

public sealed class PaymobRefundResponseDto
{
    public long TransactionId { get; set; }
    public bool Pending { get; set; }
    public bool Success { get; set; }
}
