namespace BLL.DTOs.Authentication;

/// <summary>
/// Strongly-typed configuration settings for JWT token generation and validation.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    /// <summary>
    /// Gets or sets secret Key, a value carried by this data transfer object.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets issuer, a value carried by this data transfer object.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets audience, a value carried by this data transfer object.
    /// </summary>
    public string Audience { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets expiration In Minutes, a value carried by this data transfer object.
    /// </summary>
    public int ExpirationInMinutes { get; set; } = 60;

    /// <summary>
    /// Gets or sets refresh Token Expiration In Days, a value carried by this data transfer object.
    /// </summary>
    public int RefreshTokenExpirationInDays { get; set; } = 7;
}
