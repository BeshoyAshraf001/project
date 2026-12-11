using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the consultation Attachment  entity.
/// </summary>
public class ConsultationAttachmentConfiguration : IEntityTypeConfiguration<ConsultationAttachment>
{
    /// <summary>
    /// Configures the required application operation for consultation Attachment Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ConsultationAttachment> builder)
    {
        builder.HasOne(x => x.Consultation)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.ConsultationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
