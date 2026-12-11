using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the review  entity.
/// </summary>
public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    /// <summary>
    /// Configures the required application operation for review Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasOne(x => x.Consultation)
            .WithOne(x => x.Review)
            .HasForeignKey<Review>(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Expert)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.ExpertId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ConsultationId).IsUnique();
        builder.ToTable(t =>
            t.HasCheckConstraint("CK_Review_Score", "[Score] >= 1 AND [Score] <= 5")
        );
    }
}
