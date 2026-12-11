using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the phone  entity.
/// </summary>
public class PhoneConfiguration : IEntityTypeConfiguration<Phone>
{
    /// <summary>
    /// Configures the required application operation for phone Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<Phone> builder)
    {
        builder.Property(x => x.IndicativePrice).HasPrecision(18, 2);
        builder.ToTable(t => t.HasCheckConstraint("CK_Phone_Price", "[IndicativePrice] >= 0"));
    }
}
