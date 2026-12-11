using BLL.Common;
using BLL.DTOs.Roles;

namespace BLL.Services.Roles;

/// <summary>
/// Contract for role management operations (CRUD and role assignments).
/// </summary>
public interface IRoleService
{
    Task<ServiceResponse<IEnumerable<RoleDto>>> GetAllRolesAsync();
    Task<ServiceResponse<RoleDto>> GetRoleByIdAsync(string roleId);
    Task<ServiceResponse<RoleDto>> CreateRoleAsync(CreateRoleDto dto);
    Task<ServiceResponse<RoleDto>> UpdateRoleAsync(string roleId, UpdateRoleDto dto);
    Task<ServiceResponse> DeleteRoleAsync(string roleId);
    Task<ServiceResponse> AssignRoleToUserAsync(UserRoleDto dto);
    Task<ServiceResponse> RemoveRoleFromUserAsync(UserRoleDto dto);
}
