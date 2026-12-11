using BLL.Common;
using BLL.DTOs.Users;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace BLL.Validation;

/// <summary>
/// Validation helpers for authentication and registration flows.
/// </summary>
public static class AuthValidation
{
    public static ServiceResponse<T>? RequireNotBlank<T>(string? value, string message) =>
        CommonValidation.RequireNotBlank<T>(value, message);

    public static ServiceResponse<T>? ValidateEmailFormat<T>(string? email)
    {
        var value = email?.Trim();
        if (string.IsNullOrWhiteSpace(value))
            return ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.EmailAddressIsRequired);
        if (value.Length > 254 || !System.Text.RegularExpressions.Regex.IsMatch(value, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
        {
            return ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.InvalidEmailAddressFormat);
        }
        return null;
    }

    public static ServiceResponse<T>? ValidatePasswordPresent<T>(string? password) =>
        string.IsNullOrWhiteSpace(password)
            ? ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.PasswordIsRequired)
            : password.Length > 128
                ? ServiceResponse<T>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.PasswordCannotExceed128Characters)
                : null;

    public static async Task<ServiceResponse<T>?> ValidateEmailForRegistrationAsync<T>(
        UserManager<AppUser> userManager,
        string? email
    )
    {
        var formatError = ValidateEmailFormat<T>(email);
        if (formatError is not null)
            return formatError;

        var existingByEmail = await userManager.FindByEmailAsync(email!.Trim());
        if (existingByEmail is not null)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.EmailIsAlreadyRegistered
            );

        return null;
    }

    /// <summary>
    /// Validates registration Role as part of the auth Validation workflow.
    /// </summary>
    public static ServiceResponse<UserDto>? ValidateRegistrationRole(
        string? roleName,
        out AppRoles targetRole
    )
    {
        targetRole = AppRoles.Customer;
        if (string.IsNullOrWhiteSpace(roleName))
            return null;

        if (roleName.Equals(AppRolesExtensions.Expert, StringComparison.OrdinalIgnoreCase))
        {
            targetRole = AppRoles.Expert;
            return null;
        }

        if (roleName.Equals(AppRolesExtensions.Customer, StringComparison.OrdinalIgnoreCase))
            return null;

        return ServiceResponse<UserDto>.Failure(
            ServiceResponseStatusCodes.BadRequest,
            ServiceResponseMessages.RoleMustBeCustomerOrExpert
        );
    }

    public static ServiceResponse<T>? ValidateLoginUser<T>(AppUser? user)
    {
        if (user is null)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.InvalidEmailOrPassword
            );

        if (!user.IsActive)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                ServiceResponseMessages.ThisAccountHasBeenSuspended
            );

        return null;
    }

    public static ServiceResponse<T>? ValidateSignInResult<T>(SignInResult signInResult)
    {
        if (signInResult.IsLockedOut)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.AccountIsLockedOutDueToMultipleFailedLoginAttempts
            );

        if (signInResult.IsNotAllowed)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.UserSignInIsNotPermitted
            );

        if (!signInResult.Succeeded)
            return ServiceResponse<T>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.InvalidEmailOrPassword
            );

        return null;
    }
}
