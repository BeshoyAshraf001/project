using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Transfers register Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class RegisterDto
{
    /// <summary>
    /// Gets or sets first Name, a value carried by this data transfer object.
    /// </summary>
    [Required(ErrorMessage = "First name is required."), StringLength(100, MinimumLength = 3, ErrorMessage = "First name must be between 3 and 100 characters.")]
    public string? FirstName { get; set; }
    /// <summary>
    /// Gets or sets last Name, a value carried by this data transfer object.
    /// </summary>
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
    public string? LastName { get; set; }

    [Required, RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must contain 11 digits.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [
        Required(ErrorMessage = "Email address is required."),
        RegularExpression(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", ErrorMessage = "Invalid email address format."),
        StringLength(254, ErrorMessage = "Email address cannot exceed 254 characters.")
    ]
    /// <summary>
    /// Gets or sets email, a value carried by this data transfer object.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    [
        Required(ErrorMessage = "Password is required."),
        StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 128 characters."),
        DataType(DataType.Password)
    ]
    /// <summary>
    /// Gets or sets password, a value carried by this data transfer object.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Optional role: "Customer" (default) or "Expert".
    /// </summary>
    public string? Role { get; set; }
}
