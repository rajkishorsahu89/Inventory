using ERP.Modules.Crm.Domain.Marketing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class MarketingAbTestConfiguration : IEntityTypeConfiguration<MarketingAbTest>
{
    public void Configure(EntityTypeBuilder<MarketingAbTest> builder)
    {
        builder.ToTable("MarketingAbTests");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.WinnerCriteria).HasMaxLength(50).IsRequired();
        builder.HasMany(t => t.Variants)
            .WithOne()
            .HasForeignKey(v => v.AbTestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(t => t.TenantId);
    }
}

public class MarketingAbTestVariantConfiguration : IEntityTypeConfiguration<MarketingAbTestVariant>
{
    public void Configure(EntityTypeBuilder<MarketingAbTestVariant> builder)
    {
        builder.ToTable("MarketingAbTestVariants");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Label).HasMaxLength(50).IsRequired();
        builder.Property(v => v.TemplateName).HasMaxLength(200).IsRequired();
        builder.HasIndex(v => v.TenantId);
        builder.HasIndex(v => v.AbTestId);
    }
}

public class MarketingTrackedLinkConfiguration : IEntityTypeConfiguration<MarketingTrackedLink>
{
    public void Configure(EntityTypeBuilder<MarketingTrackedLink> builder)
    {
        builder.ToTable("MarketingTrackedLinks");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.OriginalUrl).HasMaxLength(2000).IsRequired();
        builder.Property(l => l.ShortCode).HasMaxLength(50).IsRequired();
        builder.Property(l => l.UtmSource).HasMaxLength(100);
        builder.Property(l => l.UtmMedium).HasMaxLength(100);
        builder.Property(l => l.UtmCampaign).HasMaxLength(100);
        builder.Property(l => l.UtmTerm).HasMaxLength(100);
        builder.Property(l => l.UtmContent).HasMaxLength(100);
        builder.HasIndex(l => l.TenantId);
    }
}

public class MarketingCampaignRoiConfiguration : IEntityTypeConfiguration<MarketingCampaignRoi>
{
    public void Configure(EntityTypeBuilder<MarketingCampaignRoi> builder)
    {
        builder.ToTable("MarketingCampaignRois");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.RevenueGoal).HasColumnType("decimal(18,2)");
        builder.Property(r => r.ActualRevenue).HasColumnType("decimal(18,2)");
        builder.Property(r => r.Currency).HasMaxLength(10).IsRequired();
        builder.HasIndex(r => r.TenantId);
    }
}

public class MarketingContactImportBatchConfiguration : IEntityTypeConfiguration<MarketingContactImportBatch>
{
    public void Configure(EntityTypeBuilder<MarketingContactImportBatch> builder)
    {
        builder.ToTable("MarketingContactImportBatches");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.FileName).HasMaxLength(300).IsRequired();
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(b => b.TenantId);
    }
}

public class MarketingContactConsentConfiguration : IEntityTypeConfiguration<MarketingContactConsent>
{
    public void Configure(EntityTypeBuilder<MarketingContactConsent> builder)
    {
        builder.ToTable("MarketingContactConsents");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Phone).HasMaxLength(20).IsRequired();
        builder.Property(c => c.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.WhatsApp).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Email).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Sms).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(c => c.TenantId);
    }
}

public class MarketingOptInFormConfiguration : IEntityTypeConfiguration<MarketingOptInForm>
{
    public void Configure(EntityTypeBuilder<MarketingOptInForm> builder)
    {
        builder.ToTable("MarketingOptInForms");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Name).HasMaxLength(200).IsRequired();
        builder.Property(f => f.EmbedToken).HasMaxLength(50).IsRequired();
        builder.HasIndex(f => f.TenantId);
    }
}

public class MarketingQrCodeConfiguration : IEntityTypeConfiguration<MarketingQrCode>
{
    public void Configure(EntityTypeBuilder<MarketingQrCode> builder)
    {
        builder.ToTable("MarketingQrCodes");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Name).HasMaxLength(200).IsRequired();
        builder.Property(q => q.WhatsappNumber).HasMaxLength(20).IsRequired();
        builder.Property(q => q.PrefillText).HasMaxLength(500);
        builder.Property(q => q.TargetUrl).HasMaxLength(2000).IsRequired();
        builder.HasIndex(q => q.TenantId);
    }
}
