namespace BLL.DTOs.Users;

/// <summary>
/// Transfers user Dto data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class UserDto
{
    /// <summary>
    /// Gets or sets id, a value carried by this data transfer object.
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets first Name, a value carried by this data transfer object.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets last Name, a value carried by this data transfer object.
    /// </summary>
    public string LastName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets name, a value carried by this data transfer object.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets user Name, a value carried by this data transfer object.
    /// </summary>
    public string UserName { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets email, a value carried by this data transfer object.
    /// </summary>
    public string Email { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets is Active, a value carried by this data transfer object.
    /// </summary>
    public bool IsActive { get; set; } = true;
    /// <summary>
    /// Gets or sets roles, a value carried by this data transfer object.
    /// </summary>
    public IList<string> Roles { get; set; } = new List<string>();
}
