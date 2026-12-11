using Microsoft.AspNetCore.Identity;

namespace DAL.User;

/// <summary>
/// Represents the app User domain data persisted by the application, including its state and relationships.
/// </summary>
public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}".Trim();
}
