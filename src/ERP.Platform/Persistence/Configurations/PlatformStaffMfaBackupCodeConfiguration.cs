using ERP.Platform.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class PlatformStaffMfaBackupCodeConfiguration : IEntityTypeConfiguration<PlatformStaffMfaBackupCode>
{
    public void Configure(EntityTypeBuilder<PlatformStaffMfaBackupCode> builder)
    {
        builder.ToTable("PlatformStaffMfaBackupCodes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.CodeHash).HasMaxLength(200).IsRequired();
        builder.HasIndex(c => new { c.StaffUserId, c.Used });
    }
}
