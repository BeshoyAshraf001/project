using BLL.Common;
using BLL.DTOs.Roles;
using BLL.Validation;
using DAL;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services.Roles;

/// <summary>
/// Implements role management operations using ASP.NET Core Identity.
/// </summary>
public class RoleService(RoleManager<AppRole> roleManager, UserManager<AppUser> userManager)
    : IRoleService
{
    /// <summary>
    /// Returns all roles Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse<IEnumerable<RoleDto>>> GetAllRolesAsync()
    {
        var roles = await roleManager
            .Roles.Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name ?? string.Empty,
                Description = r.Description,
                CreatedAt = r.CreatedAt,
            })
            .ToListAsync();

        return ServiceResponse<IEnumerable<RoleDto>>.Success(roles);
    }

    /// <summary>
    /// Returns role By Id Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse<RoleDto>> GetRoleByIdAsync(string roleId)
    {
        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null)
            return ServiceResponse<RoleDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.RoleNotFound(roleId)
            );

        return ServiceResponse<RoleDto>.Success(
            new RoleDto
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                CreatedAt = role.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Creates role Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse<RoleDto>> CreateRoleAsync(CreateRoleDto dto)
    {
        var exists = await roleManager.RoleExistsAsync(dto.Name);
        if (exists)
            return ServiceResponse<RoleDto>.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.RoleAlreadyExists(dto.Name)
            );

        var role = new AppRole
        {
            Name = dto.Name,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow,
        };

        var result = await roleManager.CreateAsync(role);
        var identityError = IdentityValidation.CheckResult<RoleDto>(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse<RoleDto>.Success(
            new RoleDto
            {
                Id = role.Id,
                Name = role.Name,
                Description = role.Description,
                CreatedAt = role.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Updates role Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse<RoleDto>> UpdateRoleAsync(string roleId, UpdateRoleDto dto)
    {
        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null)
            return ServiceResponse<RoleDto>.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.RoleNotFound(roleId)
            );

        if (!string.Equals(role.Name, dto.Name, StringComparison.OrdinalIgnoreCase))
        {
            var existingWithSameName = await roleManager.FindByNameAsync(dto.Name);
            if (existingWithSameName is not null && existingWithSameName.Id != roleId)
                return ServiceResponse<RoleDto>.Failure(
                    ServiceResponseStatusCodes.Conflict,
                    ServiceResponseMessages.RoleAlreadyExists(dto.Name)
                );

            role.Name = dto.Name;
        }

        role.Description = dto.Description;

        var result = await roleManager.UpdateAsync(role);
        var identityError = IdentityValidation.CheckResult<RoleDto>(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse<RoleDto>.Success(
            new RoleDto
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                CreatedAt = role.CreatedAt,
            }
        );
    }

    /// <summary>
    /// Deletes role Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse> DeleteRoleAsync(string roleId)
    {
        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null)
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.RoleNotFound(roleId)
            );

        var result = await roleManager.DeleteAsync(role);
        var identityError = IdentityValidation.CheckResult(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse.Success();
    }

    /// <summary>
    /// Executes the assign Role To User Async operation for role Service.
    /// </summary>
    public async Task<ServiceResponse> AssignRoleToUserAsync(UserRoleDto dto)
    {
        var user = await userManager.FindByIdAsync(dto.UserId);
        if (user is null)
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.UserIdNotFound(dto.UserId)
            );

        var roleExists = await roleManager.RoleExistsAsync(dto.RoleName);
        if (!roleExists)
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.RoleDoesNotExist(dto.RoleName)
            );

        if (await userManager.IsInRoleAsync(user, dto.RoleName))
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.Conflict,
                ServiceResponseMessages.UserAlreadyInRole(dto.RoleName)
            );

        var result = await userManager.AddToRoleAsync(user, dto.RoleName);
        var identityError = IdentityValidation.CheckResult(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse.Success();
    }

    /// <summary>
    /// Removes role From User Async as part of the role Service workflow.
    /// </summary>
    public async Task<ServiceResponse> RemoveRoleFromUserAsync(UserRoleDto dto)
    {
        var user = await userManager.FindByIdAsync(dto.UserId);
        if (user is null)
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.NotFound,
                ServiceResponseMessages.UserIdNotFound(dto.UserId)
            );

        if (!await userManager.IsInRoleAsync(user, dto.RoleName))
            return ServiceResponse.Failure(
                ServiceResponseStatusCodes.BadRequest,
                ServiceResponseMessages.UserNotAssignedToRole(dto.RoleName)
            );

        var result = await userManager.RemoveFromRoleAsync(user, dto.RoleName);
        var identityError = IdentityValidation.CheckResult(result);
        if (identityError is not null)
            return identityError;

        return ServiceResponse.Success();
    }
}
