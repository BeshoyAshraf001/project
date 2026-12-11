using System.Reflection;
using DAL.Entities;
using DAL.Role;
using DAL.User;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DAL.Data;

/// <summary>EF Core database boundary for Identity and Mobile Advisor domain records.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, AppRole, string>(options)
{
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<ExpertProfile> ExpertProfiles => Set<ExpertProfile>();
    public DbSet<ExpertSpecialty> ExpertSpecialties => Set<ExpertSpecialty>();
    public DbSet<Phone> Phones => Set<Phone>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<ConsultationAttachment> ConsultationAttachments => Set<ConsultationAttachment>();
    public DbSet<ExpertRecommendation> ExpertRecommendations => Set<ExpertRecommendation>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Report> Reports => Set<Report>();

    /// <summary>Loads the explicit relationship, index, precision, and constraint mappings.</summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
