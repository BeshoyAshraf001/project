using BLL.DTOs.Payments;

namespace WebApplicationIdentity.Extensions.Payments;

/// <summary>
/// Defines the paymob Service Extensions component and its responsibility within the backend application.
/// </summary>
public static class PaymobServiceExtensions
{
    /// <summary>
    /// Adds paymob Configuration as part of the paymob Service Extensions workflow.
    /// </summary>
    public static IServiceCollection AddPaymobConfiguration(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.Configure<PaymobSettings>(configuration.GetSection(PaymobSettings.SectionName));
        return services;
    }
}
