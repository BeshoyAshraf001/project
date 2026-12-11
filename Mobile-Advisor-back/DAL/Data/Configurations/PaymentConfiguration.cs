using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the payment  entity.
/// </summary>
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <summary>
    /// Configures the required application operation for payment Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasOne(x => x.Consultation)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.TransactionReference).HasMaxLength(200);
        builder.Property(x => x.ProviderTransactionId).HasMaxLength(100);
        builder.Property(x => x.CheckoutUrl).HasMaxLength(2048);
        builder.ToTable(t => t.HasCheckConstraint("CK_Payment_Amount", "[Amount] >= 0"));
    }
}
