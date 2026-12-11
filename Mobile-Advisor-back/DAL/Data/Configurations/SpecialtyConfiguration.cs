using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the specialty  entity.
/// </summary>
public class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    /// <summary>
    /// Configures the required application operation for specialty Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.HasIndex(s => s.Code).IsUnique();
        builder.Property(s => s.Code).HasMaxLength(50);
        builder.Property(s => s.NameAr).HasMaxLength(100);
        builder.Property(s => s.NameEn).HasMaxLength(100);
    }
}
