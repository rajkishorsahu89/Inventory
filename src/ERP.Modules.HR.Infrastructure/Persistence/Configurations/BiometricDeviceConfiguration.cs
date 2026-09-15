using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class BiometricDeviceConfiguration : IEntityTypeConfiguration<BiometricDevice>
{
    public void Configure(EntityTypeBuilder<BiometricDevice> builder)
    {
        builder.ToTable("BiometricDevices");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Label).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Provider).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.SyncMode).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(d => d.VendorApiCredentialProtected).HasMaxLength(4000);

        // Globally unique, not per-tenant: GetByTokenHash looks a device up before
        // any tenant is known (that's the point of it), so the hash itself is what
        // must be unique across every tenant, not scoped by one.
        builder.HasIndex(d => d.TokenHash).IsUnique();
    }
}
