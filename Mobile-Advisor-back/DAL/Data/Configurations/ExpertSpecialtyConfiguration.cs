using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the expert Specialty  entity.
/// </summary>
public class ExpertSpecialtyConfiguration : IEntityTypeConfiguration<ExpertSpecialty>
{
    /// <summary>
    /// Configures the required application operation for expert Specialty Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ExpertSpecialty> builder)
    {
        builder.HasKey(x => new { x.ExpertProfileId, x.SpecialtyId });

        builder.HasOne(x => x.ExpertProfile)
            .WithMany(x => x.ExpertSpecialties)
            .HasForeignKey(x => x.ExpertProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Specialty)
            .WithMany(x => x.ExpertSpecialties)
            .HasForeignKey(x => x.SpecialtyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
