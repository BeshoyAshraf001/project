using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Payments;

/// <summary>
/// Request DTO for initiating a Paymob payment session.
/// </summary>
public class PaymentRequestDto
{
    /// <summary>
    /// Gets or sets amount, a value carried by this data transfer object.
    /// </summary>
    [Range(1, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }
    /// <summary>
    /// Gets or sets currency, a value carried by this data transfer object.
    /// </summary>
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "EGP";

    /// <summary>
    /// Gets or sets merchant Order Id, a value carried by this data transfer object.
    /// </summary>
    public string? MerchantOrderId { get; set; }
    /// <summary>
    /// Gets or sets billing Data, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public BillingDataDto BillingData { get; set; } = new();
}
