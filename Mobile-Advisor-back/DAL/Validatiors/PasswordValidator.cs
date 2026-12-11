using DAL.User;
using Microsoft.AspNetCore.Identity;

namespace DAL.Validatiors;

/// <summary>
/// Validates password values against the application rules.
/// </summary>
public class PasswordValidator : IPasswordValidator<AppUser>
{
    /// <summary>
    /// Validates async as part of the password Validator workflow.
    /// </summary>
    public Task<IdentityResult> ValidateAsync(
        UserManager<AppUser> manager,
        AppUser user,
        string? password
    )
    {
        if (
            password is not null
            && !password.Any(character =>
                !char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character)
            )
        )
        {
            return Task.FromResult(
                IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "PasswordRequiresSymbol",
                        Description = "Password must contain at least one symbol.",
                    }
                )
            );
        }

        // check if password contain username or email
        if (
            (
                !string.IsNullOrEmpty(user.UserName)
                && password?.Contains(user.UserName, StringComparison.OrdinalIgnoreCase) == true
            )
            || (
                !string.IsNullOrEmpty(user.Email)
                && password?.Contains(user.Email, StringComparison.OrdinalIgnoreCase) == true
            )
        )
        {
            return Task.FromResult(
                IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "PasswordContainsUsernameOrEmail",
                        Description = "Password cannot contain username or email.",
                    }
                )
            );
        }

        // check if password contain common pattern
        if (
            password?.Contains("123456", StringComparison.OrdinalIgnoreCase) == true
            || password?.Contains("password", StringComparison.OrdinalIgnoreCase) == true
        )
        {
            return Task.FromResult(
                IdentityResult.Failed(
                    new IdentityError
                    {
                        Code = "PasswordContainsCommonPattern",
                        Description = "Password cannot contain common patterns.",
                    }
                )
            );
        }

        return Task.FromResult(IdentityResult.Success);
    }
}
