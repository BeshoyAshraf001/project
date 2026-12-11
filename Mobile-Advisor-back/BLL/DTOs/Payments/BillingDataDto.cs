using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Payments;

/// <summary>
/// Customer billing details required by Paymob payment key generation.
/// </summary>
public class BillingDataDto
{
    /// <summary>
    /// Gets or sets first Name, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string FirstName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets last Name, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string LastName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets email, a value carried by this data transfer object.
    /// </summary>
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets phone Number, a value carried by this data transfer object.
    /// </summary>
    [Required]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets street, a value carried by this data transfer object.
    /// </summary>
    public string Street { get; set; } = "NA";
    /// <summary>
    /// Gets or sets building, a value carried by this data transfer object.
    /// </summary>
    public string Building { get; set; } = "NA";
    /// <summary>
    /// Gets or sets floor, a value carried by this data transfer object.
    /// </summary>
    public string Floor { get; set; } = "NA";
    /// <summary>
    /// Gets or sets apartment, a value carried by this data transfer object.
    /// </summary>
    public string Apartment { get; set; } = "NA";
    /// <summary>
    /// Gets or sets city, a value carried by this data transfer object.
    /// </summary>
    public string City { get; set; } = "Cairo";
    /// <summary>
    /// Gets or sets country, a value carried by this data transfer object.
    /// </summary>
    public string Country { get; set; } = "EG";
}
