using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Roles;

/// <summary>
/// Data transfer object for updating an existing role.
/// </summary>
public class UpdateRoleDto
{
    [
        Required(ErrorMessage = "Role name is required."),
        StringLength(
            50,
            MinimumLength = 2,
            ErrorMessage = "Role name must be between 2 and 50 characters."
        ),
        DefaultValue("Customer")
    ]
    /// <summary>
    /// Gets or sets name, a value carried by this data transfer object.
    /// </summary>
    public string Name { get; set; } = "Customer";

    [
        StringLength(250, ErrorMessage = "Description cannot exceed 250 characters."),
        DefaultValue("Customer requesting new/used phone consultations and rating experts")
    ]
    /// <summary>
    /// Gets or sets description, a value carried by this data transfer object.
    /// </summary>
    public string Description { get; set; } = "Customer requesting new/used phone consultations and rating experts";
}
