using BLL.Common;
using BLL.DTOs.Users;

namespace BLL.Services.Users;

/// <summary>
/// Contract for managing user accounts.
/// </summary>
public interface IUserService
{
    Task<ServiceResponse<IEnumerable<UserDto>>> GetAllUsersAsync();
    Task<ServiceResponse<UserDto>> GetUserByIdAsync(string userId);
    Task<ServiceResponse<UserDto>> UpdateUserAsync(string userId, UpdateUserDto dto);
    Task<ServiceResponse> DeleteUserAsync(string userId);
}
