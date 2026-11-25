using ERP.Modules.Crm.Domain.Broadcast;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class BroadcastCampaignConfiguration : IEntityTypeConfiguration<BroadcastCampaign>
{
    public void Configure(EntityTypeBuilder<BroadcastCampaign> builder)
    {
        builder.ToTable("BroadcastCampaigns");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Channel).HasMaxLength(50).IsRequired();
        builder.Property(c => c.TemplateName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(50);
        builder.HasMany<BroadcastRecipient>().WithOne().HasForeignKey(r => r.BroadcastId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.TenantId);
    }
}

public class BroadcastAutomationConfiguration : IEntityTypeConfiguration<BroadcastAutomation>
{
    public void Configure(EntityTypeBuilder<BroadcastAutomation> builder)
    {
        builder.ToTable("BroadcastAutomations");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Channel).HasMaxLength(50).IsRequired().HasDefaultValue("WhatsApp");
        builder.Property(a => a.TemplateName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.AgentScript);
        builder.HasIndex(a => a.TenantId);
    }
}

public class BroadcastRecipientConfiguration : IEntityTypeConfiguration<BroadcastRecipient>
{
    public void Configure(EntityTypeBuilder<BroadcastRecipient> builder)
    {
        builder.ToTable("BroadcastRecipients");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Phone).HasMaxLength(50).IsRequired();
        builder.Property(r => r.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(r => r.ErrorMessage).HasMaxLength(500);
        builder.HasIndex(r => r.BroadcastId);
        builder.HasIndex(r => r.TenantId);
    }
}
