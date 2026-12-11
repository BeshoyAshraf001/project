using System.Security.Claims;
using DAL.Authorization;
using DAL.Entities;
using DAL.Enums.Experts;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DAL.Data;

/// <summary>
/// Seeds default roles, permissions, admin account, specialties, approved experts, and sample phones.
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Seeds async as part of the db Initializer workflow.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        try
        {
            await context.Database.MigrateAsync();

            // 1. Seed Roles
            var roleDescriptions = new Dictionary<AppRoles, string>
            {
                {
                    AppRoles.Admin,
                    "Platform administrator managing users, experts, phones, and reports"
                },
                {
                    AppRoles.Expert,
                    "Approved smartphone expert providing consultations and recommendations"
                },
                {
                    AppRoles.Customer,
                    "Customer requesting new/used phone consultations and rating experts"
                },
            };

            foreach (var roleEnum in Enum.GetValues<AppRoles>())
            {
                var roleName = roleEnum.ToString();
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(
                        new AppRole
                        {
                            Name = roleName,
                            Description = roleDescriptions[roleEnum],
                            CreatedAt = DateTime.UtcNow,
                        }
                    );
                }
            }

            // 2. Seed Admin Role Claims
            await SeedRoleClaimsAsync(
                roleManager,
                AppRoles.Admin.ToString(),
                [
                    Permissions.UsersView,
                    Permissions.UsersEdit,
                    Permissions.UsersDelete,
                    Permissions.RolesManage,
                    Permissions.ExpertsApprove,
                    Permissions.PhonesManage,
                    Permissions.ReviewsModerate,
                    Permissions.ReportsManage,
                ]
            );

            // 3. Seed Admin User & Sample Customer
            await SeedUserAsync(
                userManager,
                "admin@mobileadvisor.local",
                "System",
                "Admin",
                "Admin@Mobile9!",
                AppRoles.Admin
            );
            await SeedUserAsync(
                userManager,
                "customer@mobileadvisor.local",
                "Ahmed",
                "Customer",
                "Customer@Mobile9!",
                AppRoles.Customer
            );

            // 4. Seed Specialties
            if (!await context.Specialties.AnyAsync())
            {
                context.Specialties.AddRange(
                    new Specialty
                    {
                        Code = "new",
                        NameAr = "هواتف جديدة",
                        NameEn = "New Phones",
                        Description = "New smartphone recommendations and comparisons",
                    },
                    new Specialty
                    {
                        Code = "used",
                        NameAr = "هواتف مستعملة",
                        NameEn = "Used Phones",
                        Description = "Initial used phone inspection and valuation",
                    },
                    new Specialty
                    {
                        Code = "general",
                        NameAr = "أسئلة عامة",
                        NameEn = "General Questions",
                        Description = "General smartphone advice",
                    }
                );
                await context.SaveChangesAsync();
            }

            // 5. Seed Approved Experts
            var specialties = await context.Specialties.ToListAsync();
            await SeedExpertAsync(
                context,
                userManager,
                "karim.expert@mobileadvisor.local",
                "Karim",
                "Hassan",
                "كريم حسن",
                "Karim Hassan",
                "خبير فحص الهواتف المستعملة والبطاريات والشاشات بخبرة 7 سنوات.",
                7,
                150m,
                4.9,
                124,
                false,
                specialties.Where(s => s.Code is "used" or "new" or "general").Select(s => s.Id)
            );

            await SeedExpertAsync(
                context,
                userManager,
                "sara.expert@mobileadvisor.local",
                "Sara",
                "Mahmoud",
                "سارة محمود",
                "Sara Mahmoud",
                "متخصصة ترشيح الهواتف الجديدة ومقارنة الكاميرات والأداء حسب الميزانية.",
                5,
                100m,
                4.8,
                98,
                false,
                specialties.Where(s => s.Code is "new" or "general").Select(s => s.Id)
            );

            await SeedExpertAsync(
                context,
                userManager,
                "omar.expert@mobileadvisor.local",
                "Omar",
                "Tarek",
                "عمر طارق",
                "Omar Tarek",
                "مستشار هواتف مستعملة ومجاني للأسئلة العامة السريعة.",
                4,
                0m,
                4.7,
                65,
                false,
                specialties.Where(s => s.Code is "used" or "general").Select(s => s.Id)
            );

            // 6. Seed Phone Catalog
            if (!await context.Phones.AnyAsync())
            {
                context.Phones.AddRange(
                    new Phone
                    {
                        Brand = "Samsung",
                        Model = "Galaxy A55 5G",
                        IndicativePrice = 18500m,
                        Processor = "Exynos 1480",
                        Ram = "8GB",
                        Storage = "256GB",
                        Camera = "50MP OIS + 12MP + 5MP",
                        Battery = "5000mAh 25W",
                        Display = "6.6\" Super AMOLED 120Hz",
                        SpecsSummary =
                            "Balanced daily driver with IP67 water resistance and strong AMOLED screen.",
                        IsNew = true,
                        IsActive = true,
                    },
                    new Phone
                    {
                        Brand = "Xiaomi",
                        Model = "Redmi Note 13 Pro 5G",
                        IndicativePrice = 16000m,
                        Processor = "Snapdragon 7s Gen 2",
                        Ram = "8GB",
                        Storage = "256GB",
                        Camera = "200MP OIS + 8MP + 2MP",
                        Battery = "5100mAh 67W",
                        Display = "6.67\" AMOLED 120Hz",
                        SpecsSummary =
                            "High-resolution camera and fast 67W charging for mid-range budgets.",
                        IsNew = true,
                        IsActive = true,
                    },
                    new Phone
                    {
                        Brand = "Apple",
                        Model = "iPhone 13 (Used)",
                        IndicativePrice = 24000m,
                        Processor = "Apple A15 Bionic",
                        Ram = "4GB",
                        Storage = "128GB",
                        Camera = "12MP Dual OIS",
                        Battery = "3240mAh",
                        Display = "6.1\" Super Retina XDR OLED",
                        SpecsSummary =
                            "Check battery health (>= 85%), True Tone, Face ID, and original screen before buying.",
                        IsNew = false,
                        IsActive = true,
                    },
                    new Phone
                    {
                        Brand = "Realme",
                        Model = "Realme 12 Pro+",
                        IndicativePrice = 19500m,
                        Processor = "Snapdragon 7s Gen 2",
                        Ram = "12GB",
                        Storage = "256GB",
                        Camera = "50MP + 64MP Periscope Telephoto",
                        Battery = "5000mAh 67W",
                        Display = "6.7\" Curved AMOLED 120Hz",
                        SpecsSummary =
                            "Best-in-class portrait telephoto zoom in the mid-range segment.",
                        IsNew = true,
                        IsActive = true,
                    }
                );
                await context.SaveChangesAsync();
            }
        }
        catch (Exception)
        {
            throw;
        }
    }

    /// <summary>
    /// Seeds user Async as part of the db Initializer workflow.
    /// </summary>
    private static async Task<AppUser?> SeedUserAsync(
        UserManager<AppUser> userManager,
        string email,
        string firstName,
        string lastName,
        string password,
        AppRoles role
    )
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role.ToString());
            return user;
        }

        return null;
    }

    /// <summary>
    /// Seeds expert Async as part of the db Initializer workflow.
    /// </summary>
    private static async Task SeedExpertAsync(
        AppDbContext context,
        UserManager<AppUser> userManager,
        string email,
        string firstName,
        string lastName,
        string nameAr,
        string nameEn,
        string bio,
        int experienceYears,
        decimal price,
        double rating,
        int consultationCount,
        bool isOnline,
        IEnumerable<int> specialtyIds
    )
    {
        var user = await SeedUserAsync(
            userManager,
            email,
            firstName,
            lastName,
            "Expert@Mobile9!",
            AppRoles.Expert
        );
        if (user is null)
            return;

        if (await context.ExpertProfiles.AnyAsync(e => e.UserId == user.Id))
            return;

        var expert = new ExpertProfile
        {
            UserId = user.Id,
            NameAr = nameAr,
            NameEn = nameEn,
            Bio = bio,
            ExperienceYears = experienceYears,
            ApprovalStatus = ExpertApprovalStatus.Approved,
            IsAvailable = true,
            IsOnline = isOnline,
            ConsultationPrice = price,
            Currency = "EGP",
            Rating = rating,
            ConsultationCount = consultationCount,
        };

        foreach (var specId in specialtyIds)
        {
            expert.ExpertSpecialties.Add(new ExpertSpecialty { SpecialtyId = specId });
        }

        context.ExpertProfiles.Add(expert);
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds role Claims Async as part of the db Initializer workflow.
    /// </summary>
    private static async Task SeedRoleClaimsAsync(
        RoleManager<AppRole> roleManager,
        string roleName,
        IEnumerable<string> permissions
    )
    {
        var role = await roleManager.FindByNameAsync(roleName);
        if (role is null)
            return;

        var existingClaims = await roleManager.GetClaimsAsync(role);
        foreach (var permission in permissions)
        {
            if (!existingClaims.Any(c => c.Type == AppClaims.Permission && c.Value == permission))
            {
                await roleManager.AddClaimAsync(role, new Claim(AppClaims.Permission, permission));
            }
        }
    }
}
