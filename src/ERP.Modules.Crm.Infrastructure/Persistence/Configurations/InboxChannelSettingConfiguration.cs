using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class InboxChannelSettingConfiguration : IEntityTypeConfiguration<InboxChannelSetting>
{
    public void Configure(EntityTypeBuilder<InboxChannelSetting> b)
    {
        b.ToTable("InboxChannelSettings", "crm");
        b.HasKey(x => x.Id);

        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.AccessToken).HasMaxLength(1000);
        b.Property(x => x.AppSecret).HasMaxLength(500);
        b.Property(x => x.WebhookVerifyToken).HasMaxLength(200);
        b.Property(x => x.PhoneNumberId).HasMaxLength(100);
        b.Property(x => x.WabaId).HasMaxLength(100);
        b.Property(x => x.PageId).HasMaxLength(100);
        b.Property(x => x.SmtpHost).HasMaxLength(300);
        b.Property(x => x.SmtpUser).HasMaxLength(300);
        b.Property(x => x.SmtpPassword).HasMaxLength(500);
        b.Property(x => x.FromAddress).HasMaxLength(300);
        b.Property(x => x.FromName).HasMaxLength(200);

        b.HasIndex(x => new { x.TenantId, x.Channel }).IsUnique();
    }
}
