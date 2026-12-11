using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Data transfer object for user login.
/// </summary>
public class LoginDto
{
    /// <summary>
    /// Email of the user.
    /// </summary>
    [
        Required(ErrorMessage = "Email is required."),
        RegularExpression(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", ErrorMessage = "Invalid email address format."),
        StringLength(254, ErrorMessage = "Email address cannot exceed 254 characters."),
        DefaultValue("customer@mobileadvisor.local")
    ]
    /// <summary>
    /// Gets or sets email, a value carried by this data transfer object.
    /// </summary>
    public string Email { get; set; } = "customer@mobileadvisor.local";

    /// <summary>
    /// Password for the user account.
    /// </summary>
    [
        Required(ErrorMessage = "Password is required."),
        StringLength(128, ErrorMessage = "Password cannot exceed 128 characters."),
        DataType(DataType.Password),
        DefaultValue("Customer@Mobile9!")
    ]
    /// <summary>
    /// Gets or sets password, a value carried by this data transfer object.
    /// </summary>
    public string Password { get; set; } = "Customer@Mobile9!";

    /// <summary>
    /// Determines whether the login cookie should persist across browser sessions.
    /// </summary>
    /// <summary>
    /// Gets or sets remember Me, a value carried by this data transfer object.
    /// </summary>
    [DefaultValue(true)]
    public bool RememberMe { get; set; } = true;
}
