using ERP.Modules.Crm.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.ToTable("Opportunities");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Title).HasMaxLength(200).IsRequired();
        builder.Property(o => o.EstimatedValue).HasPrecision(18, 2);
        builder.Property(o => o.Stage).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(o => o.TenantId);
        builder.HasIndex(o => o.ContactId);
    }
}
