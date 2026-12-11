using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Users;

/// <summary>
/// Data transfer object for updating basic user profile information.
/// </summary>
public class UpdateUserDto
{
    [
        Required(ErrorMessage = "First name is required."),
        StringLength(50, ErrorMessage = "First name cannot exceed 50 characters."),
        DefaultValue("Ahmed")
    ]
    /// <summary>
    /// Gets or sets first Name, a value carried by this data transfer object.
    /// </summary>
    public string FirstName { get; set; } = "Ahmed";

    [
        Required(ErrorMessage = "Last name is required."),
        StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters."),
        DefaultValue("Customer")
    ]
    /// <summary>
    /// Gets or sets last Name, a value carried by this data transfer object.
    /// </summary>
    public string LastName { get; set; } = "Customer";

    [
        Required(ErrorMessage = "Email address is required."),
        EmailAddress(ErrorMessage = "Invalid email format."),
        DefaultValue("customer@mobileadvisor.local")
    ]
    /// <summary>
    /// Gets or sets email, a value carried by this data transfer object.
    /// </summary>
    public string Email { get; set; } = "customer@mobileadvisor.local";
}
