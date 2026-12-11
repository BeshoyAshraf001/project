using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BLL.DTOs.Authentication;

/// <summary>
/// Transfers jwt Configraion data between the API and application layers. Its properties describe the values used for this request or response.
/// </summary>
public static class JwtConfigraion
{
    /// <summary>
    /// Returns jWt Configraion as part of the jwt Configraion workflow.
    /// </summary>
    public static IServiceCollection GetJWtConfigraion(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var jwtSettingsSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(jwtSettingsSection);
        services.AddSingleton(resolver =>
            resolver.GetRequiredService<IOptions<JwtSettings>>().Value
        );
        return services;
    }
}
