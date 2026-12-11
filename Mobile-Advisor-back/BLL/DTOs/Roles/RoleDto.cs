namespace BLL.DTOs.Roles;

/// <summary>
/// Represents role information returned to API consumers.
/// </summary>
public class RoleDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name, a value carried by this data transfer object.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets description, a value carried by this data transfer object.
    /// </summary>
    public string Description { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets created At, a value carried by this data transfer object.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
