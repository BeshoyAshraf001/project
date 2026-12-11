using BLL.DTOs.Users;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Data transfer object returned upon successful JWT authentication.
/// </summary>
public class AuthResponseDto
{
    /// <summary>
    /// Gets or sets token, a value carried by this data transfer object.
    /// </summary>
    public string Token { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets expires At, a value carried by this data transfer object.
    /// </summary>
    public DateTime ExpiresAt { get; set; }
    /// <summary>
    /// Gets or sets user, a value carried by this data transfer object.
    /// </summary>
    public UserDto User { get; set; } = new();
}
