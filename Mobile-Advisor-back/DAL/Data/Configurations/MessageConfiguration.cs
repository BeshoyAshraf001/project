using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the message  entity.
/// </summary>
public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    /// <summary>
    /// Configures the required application operation for message Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasOne(x => x.Consultation)
            .WithMany(x => x.Messages)
            .HasForeignKey(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.MediaStoragePath).HasMaxLength(1024);
        builder.Property(x => x.MediaContentType).HasMaxLength(150);
        builder.Property(x => x.MediaName).HasMaxLength(260);

        // Message stores the sender ID as an audit value; it has no user navigation.
    }
}
