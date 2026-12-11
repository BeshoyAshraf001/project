using DAL;
using DAL.User;

namespace BLL.Services.Authentication;

/// <summary>
/// Contract for generating signed JWT access tokens.
/// </summary>
public interface IJwtTokenGenerator
{
    Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(AppUser user);
}
