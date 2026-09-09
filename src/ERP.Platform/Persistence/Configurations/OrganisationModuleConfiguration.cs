using ERP.Platform.Entitlement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class OrganisationModuleConfiguration : IEntityTypeConfiguration<OrganisationModule>
{
    public void Configure(EntityTypeBuilder<OrganisationModule> builder)
    {
        builder.ToTable("OrganisationModules");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.ModuleCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(m => new { m.OrganisationId, m.ModuleCode }).IsUnique();
    }
}
