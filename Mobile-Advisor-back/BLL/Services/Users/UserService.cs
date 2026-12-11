using BLL.Common;
using BLL.DTOs.Users;
using BLL.Validation;
using DAL;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.Users;

/// <summary>
/// Implements user profile management operations using ASP.NET Core Identity.
/// </summary>
public class UserService(UserManager<AppUser> userManager) : IUserService
{
    /// <summary>
    /// Returns all users Async as part of the user Service workflow.
    /// </summary>
    public async Task<ServiceResponse<IEnumerable<UserDto>>> GetAllUsersAsync()
    {
        var users = await userManager.Users.ToListAsync();
        var userDtos = new List<UserDto>();

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            userDtos.Add(
                new UserDto
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Roles = roles,
                }
            );
        }

        return ServiceResponse<IEnumerable<UserDto>>.Success(userDtos);
    }

    /// <summary>
    /// Returns user By Id Async as part of the user Service workflow.
    /// </summary>
    public async Task<ServiceResponse<UserDto>> GetUserByIdAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse<UserDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.UserIdNotFound(userId)
            );

        var roles = await userManager.GetRolesAsync(user);

        return ServiceResponse<UserDto>.Success(
            new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = roles,
            }
        );
    }

    /// <summary>
    /// Updates user Async as part of the user Service workflow.
    /// </summary>
    public async Task<ServiceResponse<UserDto>> UpdateUserAsync(string userId, UpdateUserDto dto)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse<UserDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.UserIdNotFound(userId)
            );

        if (!string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
        {
            var existingWithEmail = await userManager.FindByEmailAsync(dto.Email);
            if (existingWithEmail is not null && existingWithEmail.Id != userId)
                return ServiceResponse<UserDto>.Failure(
                    ServiceResponseStatusCodes.Conflict,
                    ServiceResponseMessages.EmailAlreadyRegisteredToAnotherUser(dto.Email)
                );

            user.Email = dto.Email;
        }

        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;

        var result = await userManager.UpdateAsync(user);
        var identityError = IdentityValidation.CheckResult<UserDto>(result);
        if (identityError is not null)
            return identityError;

        var roles = await userManager.GetRolesAsync(user);

        return ServiceResponse<UserDto>.Success(
            new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = roles,
            }
        );
    }

    /// <summary>
    /// Deletes user Async as part of the user Service workflow.
    /// </summary>
    public async Task<ServiceResponse> DeleteUserAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.UserIdNotFound(userId)
            );

        var result = await userManager.DeleteAsync(user);
        var identityError = IdentityValidation.CheckResult(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse.Success();
    }
}
