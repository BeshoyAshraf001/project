using Microsoft.AspNetCore.Identity;

namespace DAL.Role;

/// <summary>
/// Custom application role extending ASP.NET Core IdentityRole.
/// </summary>
public class AppRole : IdentityRole
{
    /// <summary>
    /// Description explaining the purpose and permissions of this role.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when this role was created in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
