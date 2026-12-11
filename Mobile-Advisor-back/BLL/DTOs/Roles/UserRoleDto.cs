using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Roles;

/// <summary>
/// Data transfer object to assign or remove a role for a user.
/// </summary>
public class UserRoleDto
{
    /// <summary>
    /// Gets or sets user Id, a value carried by this data transfer object.
    /// </summary>
    [Required(ErrorMessage = "User ID is required.")]
    public string UserId { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets role Name, a value carried by this data transfer object.
    /// </summary>
    [Required(ErrorMessage = "Role name is required."), DefaultValue("Customer")]
    public string RoleName { get; set; } = "Customer";
}
