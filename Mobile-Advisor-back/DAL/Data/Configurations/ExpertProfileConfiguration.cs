using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the expert Profile  entity.
/// </summary>
public class ExpertProfileConfiguration : IEntityTypeConfiguration<ExpertProfile>
{
    /// <summary>
    /// Configures the required application operation for expert Profile Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ExpertProfile> builder)
    {
        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Property(x => x.ConsultationPrice).HasPrecision(18, 2);
        builder.Property(x => x.Bio).HasMaxLength(4000);
        builder.Property(x => x.Capabilities).HasMaxLength(4000);
        builder.Property(x => x.ApplicationAnswer).HasMaxLength(8000);
        builder.Property(x => x.CvFileName).HasMaxLength(260);
        builder.Property(x => x.CvContentType).HasMaxLength(150);
        builder.Property(x => x.CvStoragePath).HasMaxLength(1024);
        builder.Property(x => x.ProofFileName).HasMaxLength(260);
        builder.Property(x => x.ProofContentType).HasMaxLength(150);
        builder.Property(x => x.ProofStoragePath).HasMaxLength(1024);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);
        builder.Property(x => x.ReviewedByAdminId).HasMaxLength(450);
        builder.ToTable(t =>
            t.HasCheckConstraint("CK_ExpertProfile_Price", "[ConsultationPrice] >= 0")
        );
    }
}
