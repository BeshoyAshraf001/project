using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the consultation  entity.
/// </summary>
public class ConsultationConfiguration : IEntityTypeConfiguration<Consultation>
{
    /// <summary>
    /// Configures the required application operation for consultation Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Consultation> builder)
    {
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Expert)
            .WithMany(x => x.Consultations)
            .HasForeignKey(x => x.ExpertId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.BudgetOrDesiredPrice).HasPrecision(18, 2);
        builder.Property(x => x.AgreedPrice).HasPrecision(18, 2);
        builder.Property(x => x.AskingPrice).HasPrecision(18, 2);
        builder.Property(x => x.Usage).HasMaxLength(200);
        builder.Property(x => x.Topic).HasMaxLength(2000);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Consultation_AgreedPrice", "[AgreedPrice] >= 0");
            t.HasCheckConstraint(
                "CK_Consultation_Budget",
                "[BudgetOrDesiredPrice] IS NULL OR [BudgetOrDesiredPrice] >= 0"
            );
        });
    }
}
