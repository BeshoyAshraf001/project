namespace BLL.DTOs.Payments;

/// <summary>
/// Response DTO containing the Paymob iframe URL and order details.
/// </summary>
public class PaymentResponseDto
{
    /// <summary>
    /// Gets or sets order Id, a value carried by this data transfer object.
    /// </summary>
    public long OrderId { get; set; }
    /// <summary>
    /// Gets or sets payment Token, a value carried by this data transfer object.
    /// </summary>
    public string PaymentToken { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets payment Url, a value carried by this data transfer object.
    /// </summary>
    public string PaymentUrl { get; set; } = string.Empty;
}
