using BLL.Common;
using BLL.DTOs.Authentication;
using BLL.DTOs.Users;
using BLL.Validation;
using DAL;
using DAL.Data;
using DAL.Entities;
using DAL.Enums.Experts;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.Authentication;

/// <summary>
/// Defines or implements the application operations for auth Service, coordinating validation, business rules, and data access.
/// </summary>
public class AuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IJwtTokenGenerator jwtTokenGenerator,
    AppDbContext dbContext
) : IAuthService
{
    /// <summary>
    /// Registers async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse<UserDto>> RegisterAsync(RegisterDto dto)
    {
        var emailFormatError = AuthValidation.ValidateEmailFormat<UserDto>(dto.Email);
        if (emailFormatError is not null)
            return emailFormatError;

        var passwordError = AuthValidation.ValidatePasswordPresent<UserDto>(dto.Password);
        if (passwordError is not null)
            return passwordError;

        var emailError = await AuthValidation.ValidateEmailForRegistrationAsync<UserDto>(
            userManager,
            dto.Email
        );
        if (emailError is not null)
            return emailError;

        var (firstName, lastName) = (
            dto.FirstName?.Trim() ?? string.Empty,
            dto.LastName?.Trim() ?? string.Empty
        );
        var nameError = AuthValidation.RequireNotBlank<UserDto>(firstName, "Name is required.");
        if (nameError is not null)
            return nameError;
        if (firstName.Length < 2 || firstName.Length > 100 || lastName.Length > 50)
            return ServiceResponse<UserDto>.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.FirstNameMustBe2100CharactersAndLastNameMustBe50CharactersOrFewer
            );

        var roleError = AuthValidation.ValidateRegistrationRole(dto.Role, out var targetRole);
        if (roleError is not null)
            return roleError;

        var user = new AppUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return ServiceResponse<UserDto>.Failure(ServiceResponseStatusCodes.BadRequest, errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, targetRole.ToString());
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return ServiceResponse<UserDto>.Failure(
                ServiceResponseStatusCodes.InternalServerError,
                string.Join("; ", roleResult.Errors.Select(error => error.Description))
            );
        }

        if (targetRole == AppRoles.Expert)
        {
            var fullName = user.FullName;
            dbContext.ExpertProfiles.Add(
                new ExpertProfile
                {
                    UserId = user.Id,
                    NameAr = fullName,
                    NameEn = fullName,
                    ApprovalStatus = ExpertApprovalStatus.Pending,
                    IsAvailable = true,
                    IsOnline = false,
                    ConsultationPrice = 0m,
                    Currency = "EGP",
                }
            );
            await dbContext.SaveChangesAsync();
        }

        var roles = await userManager.GetRolesAsync(user!);

        return ServiceResponse<UserDto>.Success(
            new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Name = user.FullName,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive,
                Roles = roles,
            }
        );
    }

    /// <summary>
    /// Authenticates async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        var emailFormatError = AuthValidation.ValidateEmailFormat<AuthResponseDto>(dto.Email);
        if (emailFormatError is not null)
            return emailFormatError;

        var passwordError = AuthValidation.ValidatePasswordPresent<AuthResponseDto>(dto.Password);
        if (passwordError is not null)
            return passwordError;

        var user = await userManager.FindByEmailAsync(dto.Email.Trim());
        var userError = AuthValidation.ValidateLoginUser<AuthResponseDto>(user);
        if (userError is not null)
            return userError;
        if (!user!.IsActive)
            return ServiceResponse<AuthResponseDto>.Failure(
                ServiceResponseStatusCodes.Forbidden,
                "This account is disabled. Contact the platform administrator."
            );

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user!,
            dto.Password,
            lockoutOnFailure: true
        );

        var signInError = AuthValidation.ValidateSignInResult<AuthResponseDto>(signInResult);
        if (signInError is not null)
            return signInError;

        var roles = await userManager.GetRolesAsync(user!);
        var (token, expiresAt) = await jwtTokenGenerator.GenerateTokenAsync(user!);

        return ServiceResponse<AuthResponseDto>.Success(
            new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = new UserDto
                {
                    Id = user!.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Name = user.FullName,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    IsActive = user.IsActive,
                    Roles = roles,
                },
            }
        );
    }

    /// <summary>
    /// Signs out async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse> LogoutAsync()
    {
        await signInManager.SignOutAsync();
        return ServiceResponse.Success();
    }

    /// <summary>
    /// Changes password Async as part of the auth Service workflow.
    /// </summary>
    public async Task<ServiceResponse> ChangePasswordAsync(string userId, ChangePasswordDto dto)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.UserNotFound);

        var result = await userManager.ChangePasswordAsync(
            user,
            dto.CurrentPassword,
            dto.NewPassword
        );
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return ServiceResponse.Failure(ServiceResponseStatusCodes.BadRequest, errors);
        }

        return ServiceResponse.Success();
    }
}
