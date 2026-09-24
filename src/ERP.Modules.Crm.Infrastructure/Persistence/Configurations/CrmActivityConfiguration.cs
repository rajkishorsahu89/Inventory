using ERP.Modules.Crm.Domain.Activities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class CrmActivityConfiguration : IEntityTypeConfiguration<CrmActivity>
{
    public void Configure(EntityTypeBuilder<CrmActivity> builder)
    {
        builder.ToTable("Activities");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Notes).HasMaxLength(2000).IsRequired();
        builder.Property(a => a.Subject).HasMaxLength(200);

        builder.HasIndex(a => a.TenantId);
        builder.HasIndex(a => new { a.OpportunityId, a.OccurredAt });
        builder.HasIndex(a => new { a.LeadId, a.OccurredAt });
        builder.HasIndex(a => new { a.ContactId, a.OccurredAt });
    }
}
