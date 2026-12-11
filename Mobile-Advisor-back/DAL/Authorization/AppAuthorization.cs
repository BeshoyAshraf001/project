namespace DAL.Authorization;

/// <summary>
/// Custom claim types used across Mobile Advisor.
/// </summary>
public static class AppClaims
{
    public const string Permission = "permission";
}

/// <summary>
/// Granular permission values assigned to roles or users as claims.
/// </summary>
public static class Permissions
{
    public const string UsersView = "Permissions.Users.View";
    public const string UsersEdit = "Permissions.Users.Edit";
    public const string UsersDelete = "Permissions.Users.Delete";
    public const string RolesManage = "Permissions.Roles.Manage";
    public const string ExpertsApprove = "Permissions.Experts.Approve";
    public const string PhonesManage = "Permissions.Phones.Manage";
    public const string ReviewsModerate = "Permissions.Reviews.Moderate";
    public const string ReportsManage = "Permissions.Reports.Manage";
}

/// <summary>
/// Authorization policy names used with [Authorize(Policy = ...)].
/// </summary>
public static class AppPolicies
{
    public const string CanViewUsers = "CanViewUsers";
    public const string CanManageUsers = "CanManageUsers";
    public const string CanManageRoles = "CanManageRoles";
    public const string CanApproveExperts = "CanApproveExperts";
    public const string CanManagePhones = "CanManagePhones";
    public const string CanModerateReviews = "CanModerateReviews";
    public const string CanManageReports = "CanManageReports";
}
