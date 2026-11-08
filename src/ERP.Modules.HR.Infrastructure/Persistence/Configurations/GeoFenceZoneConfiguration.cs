using ERP.Modules.HR.Domain.GeoFencing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class GeoFenceZoneConfiguration : IEntityTypeConfiguration<GeoFenceZone>
{
    public void Configure(EntityTypeBuilder<GeoFenceZone> builder)
    {
        builder.ToTable("GeoFenceZones");
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Name).HasMaxLength(200).IsRequired();
        builder.Property(z => z.Latitude).IsRequired();
        builder.Property(z => z.Longitude).IsRequired();
        builder.Property(z => z.RadiusMeters).IsRequired();
        builder.Property(z => z.IsActive).IsRequired();
        builder.Property(z => z.BranchId);

        builder.HasIndex(z => z.TenantId);
    }
}
