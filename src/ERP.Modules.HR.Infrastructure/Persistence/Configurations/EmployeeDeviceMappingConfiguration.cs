using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeDeviceMappingConfiguration : IEntityTypeConfiguration<EmployeeDeviceMapping>
{
    public void Configure(EntityTypeBuilder<EmployeeDeviceMapping> builder)
    {
        builder.ToTable("EmployeeDeviceMappings");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.DeviceUserId).HasMaxLength(100).IsRequired();

        // One deviceUserId resolves to exactly one employee per device...
        builder.HasIndex(m => new { m.TenantId, m.DeviceId, m.DeviceUserId }).IsUnique();
        // ...and one employee has exactly one deviceUserId per device, though they
        // can be mapped across multiple different devices (main gate + a branch).
        builder.HasIndex(m => new { m.TenantId, m.DeviceId, m.EmployeeId }).IsUnique();
    }
}
