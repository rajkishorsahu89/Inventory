using ERP.Platform.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class StaffPasswordResetTokenConfiguration : IEntityTypeConfiguration<StaffPasswordResetToken>
{
    public void Configure(EntityTypeBuilder<StaffPasswordResetToken> builder)
    {
        builder.ToTable("StaffPasswordResetTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => new { t.StaffUserId, t.TokenHash });
    }
}
