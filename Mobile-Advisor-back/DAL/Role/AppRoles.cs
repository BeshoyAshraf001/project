namespace DAL.Role;

/// <summary>
/// Mobile Advisor application user roles.
/// </summary>
public enum AppRoles
{
    Admin,
    Expert,
    Customer
}

/// <summary>
/// Helper constants for <see cref="AppRoles"/>.
/// </summary>
public static class AppRolesExtensions
{
    public const string Admin = nameof(AppRoles.Admin);
    public const string Expert = nameof(AppRoles.Expert);
    public const string Customer = nameof(AppRoles.Customer);
}
