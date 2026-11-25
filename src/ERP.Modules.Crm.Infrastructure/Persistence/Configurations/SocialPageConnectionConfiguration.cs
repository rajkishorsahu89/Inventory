using ERP.Modules.Crm.Domain.SocialPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class SocialPageConnectionConfiguration : IEntityTypeConfiguration<SocialPageConnection>
{
    public void Configure(EntityTypeBuilder<SocialPageConnection> builder)
    {
        builder.ToTable("SocialPageConnections");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.SocialNetwork).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.PageId).HasMaxLength(100).IsRequired();
        builder.Property(p => p.PageName).HasMaxLength(200).IsRequired();
        builder.Property(p => p.PageAccessToken).HasMaxLength(1000).IsRequired();
        builder.Property(p => p.InstagramAccountId).HasMaxLength(100);

        builder.HasIndex(p => p.TenantId);
        builder.HasIndex(p => new { p.TenantId, p.SocialNetwork, p.PageId }).IsUnique();
    }
}
