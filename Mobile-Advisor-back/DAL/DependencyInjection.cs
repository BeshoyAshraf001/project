using DAL.Data;
using DAL.Role;
using DAL.User;
using DAL.Validatiors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using static DAL.Authorization.AppClaims;
using static DAL.Authorization.AppPolicies;
using static DAL.Authorization.Permissions;

namespace DAL;

/// <summary>
/// Registers Data Access Layer (DAL) dependencies into the service collection.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Configures DbContext, ASP.NET Core Identity, and authorization policies.
    /// </summary>
    public static IServiceCollection AddDataAccess(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("cs"))
        );

        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 2;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                options.User.RequireUniqueEmail = true;

                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedPhoneNumber = false;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager<SignInManager<AppUser>>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<PasswordValidator>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(2);
            options.SlidingExpiration = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return context.Response.WriteAsJsonAsync(
                    new { status = 401, message = "Authentication is required." }
                );
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return context.Response.WriteAsJsonAsync(
                    new
                    {
                        status = 403,
                        message = "You do not have permission to access this resource.",
                    }
                );
            };
        });

        services
            .AddAuthorizationBuilder()
            .AddPolicy(CanViewUsers, policy => policy.RequireClaim(Permission, UsersView))
            .AddPolicy(CanManageUsers, policy =>
                policy.RequireClaim(Permission, UsersEdit, UsersDelete)
            )
            .AddPolicy(CanManageRoles, policy => policy.RequireClaim(Permission, RolesManage))
            .AddPolicy(CanApproveExperts, policy => policy.RequireClaim(Permission, ExpertsApprove))
            .AddPolicy(CanManagePhones, policy => policy.RequireClaim(Permission, PhonesManage))
            .AddPolicy(CanModerateReviews, policy =>
                policy.RequireClaim(Permission, ReviewsModerate)
            )
            .AddPolicy(CanManageReports, policy => policy.RequireClaim(Permission, ReportsManage));

        return services;
    }
}
