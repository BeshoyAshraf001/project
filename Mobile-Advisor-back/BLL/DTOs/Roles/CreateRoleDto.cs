using System.ComponentModel.DataAnnotations;

namespace BLL.DTOs.Roles;

/// <summary>
/// Data transfer object for creating a new role.
/// </summary>
public class CreateRoleDto
{
    [
        Required(ErrorMessage = "Role name is required."),
        StringLength(
            50,
            MinimumLength = 2,
            ErrorMessage = "Role name must be between 2 and 50 characters."
        )]
    /// <summary>
    /// Gets or sets name, a value carried by this data transfer object.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    [
        StringLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
    /// <summary>
    /// Gets or sets description, a value carried by this data transfer object.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
