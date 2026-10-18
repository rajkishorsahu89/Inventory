using ERP.Platform.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class SubscribedAddOnConfiguration : IEntityTypeConfiguration<SubscribedAddOn>
{
    public void Configure(EntityTypeBuilder<SubscribedAddOn> builder)
    {
        builder.ToTable("SubscribedAddOns");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.ModuleCode).HasMaxLength(50).IsRequired();
        builder.Property(a => a.RazorpaySubscriptionId).HasMaxLength(100);

        builder.HasIndex(a => new { a.OrganisationId, a.ModuleCode });
    }
}
