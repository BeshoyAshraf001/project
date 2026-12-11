namespace BLL.DTOs.Payments;

/// <summary>
/// Transfers paymob Settings data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public class PaymobSettings
{
    public const string SectionName = "PaymobSettings";
    /// <summary>
    /// Gets or sets api Key, a value carried by this data transfer object.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets integration Id, a value carried by this data transfer object.
    /// </summary>
    public int IntegrationId { get; set; }
    /// <summary>
    /// Gets or sets iframe Id, a value carried by this data transfer object.
    /// </summary>
    public int IframeId { get; set; }
    /// <summary>
    /// Gets or sets hmac Secret, a value carried by this data transfer object.
    /// </summary>
    public string HmacSecret { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets base Url, a value carried by this data transfer object.
    /// </summary>
    public string BaseUrl { get; set; } = "https://accept.paymob.com/api";
    /// <summary>
    /// Gets or sets iframe Base Url, a value carried by this data transfer object.
    /// </summary>
    public string IframeBaseUrl { get; set; } = "https://accept.paymob.com/api/acceptance/iframes";
    /// <summary>
    /// Gets or sets expiration Seconds, a value carried by this data transfer object.
    /// </summary>
    public int ExpirationSeconds { get; set; } = 3600;
    public string NotificationUrl { get; set; } = string.Empty;
    public string RedirectionUrl { get; set; } = string.Empty;
}
