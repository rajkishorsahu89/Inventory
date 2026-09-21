using ERP.Platform.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class PlatformStaffSessionConfiguration : IEntityTypeConfiguration<PlatformStaffSession>
{
    public void Configure(EntityTypeBuilder<PlatformStaffSession> builder)
    {
        builder.ToTable("PlatformStaffSessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.DeviceLabel).HasMaxLength(200);
        builder.Property(s => s.IpAddress).HasMaxLength(64);
        builder.HasIndex(s => new { s.StaffUserId, s.LastSeenAt });
    }
}
