using BLL.Common;
using BLL.DTOs.Authentication;
using BLL.DTOs.Users;

namespace BLL.Services.Authentication;

/// <summary>
/// Contract for authentication operations (Registration, Login, Logout, Password changes).
/// </summary>
public interface IAuthService
{
    Task<ServiceResponse<UserDto>> RegisterAsync(RegisterDto dto);
    Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginDto dto);
    Task<ServiceResponse> LogoutAsync();
    Task<ServiceResponse> ChangePasswordAsync(string userId, ChangePasswordDto dto);
}
