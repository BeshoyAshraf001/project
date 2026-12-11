using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the expert Recommendation  entity.
/// </summary>
public class ExpertRecommendationConfiguration : IEntityTypeConfiguration<ExpertRecommendation>
{
    /// <summary>
    /// Configures the required application operation for expert Recommendation Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ExpertRecommendation> builder)
    {
        builder.HasOne(x => x.Consultation)
            .WithOne(x => x.Recommendation)
            .HasForeignKey<ExpertRecommendation>(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Expert)
            .WithMany()
            .HasForeignKey(x => x.ExpertId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
