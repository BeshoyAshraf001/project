using BLL.Services.Authentication;
using BLL.Services.MobileAdvisor;
using BLL.Services.MobileAdvisor.ConsultationService;
using BLL.Services.Payments;
using BLL.Services.Roles;
using BLL.Services.Users;
using Microsoft.Extensions.DependencyInjection;

namespace BLL;

/// <summary>Registers business rules and domain services used by the HTTP layer.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogic(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // Mobile Advisor domain services
        services.AddScoped<IExpertService, ExpertService>();
        services.AddScoped<IConsultationService, ConsultationService>();
        services.AddScoped<IPhoneService, PhoneService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddHttpClient<IPaymobService, PaymobService>();

        return services;
    }
}
