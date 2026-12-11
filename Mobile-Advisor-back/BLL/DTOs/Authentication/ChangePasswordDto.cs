using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Data transfer object for changing the current user's password.
/// </summary>
public class ChangePasswordDto
{
    /// <summary>
    /// The user's current password.
    /// </summary>
    [
        Required(ErrorMessage = "Current password is required."),
        DataType(DataType.Password),
        DefaultValue("Customer@Mobile9!")
    ]
    /// <summary>
    /// Gets or sets current Password, a value carried by this data transfer object.
    /// </summary>
    public string CurrentPassword { get; set; } = "Customer@Mobile9!";

    /// <summary>
    /// The new password meeting complexity requirements.
    /// </summary>
    [
        Required(ErrorMessage = "New password is required."),
        DataType(DataType.Password)
    ]
    /// <summary>
    /// Gets or sets new Password, a value carried by this data transfer object.
    /// </summary>
    public string NewPassword { get; set; } = string.Empty;
}
