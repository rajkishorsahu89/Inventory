using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class ProfessionalTaxSlabConfiguration : IEntityTypeConfiguration<ProfessionalTaxSlab>
{
    public void Configure(EntityTypeBuilder<ProfessionalTaxSlab> builder)
    {
        builder.ToTable("ProfessionalTaxSlabs");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.State).HasMaxLength(100).IsRequired();
        builder.Property(s => s.MinIncome).HasPrecision(12, 2);
        builder.Property(s => s.MaxIncome).HasPrecision(12, 2);
        builder.Property(s => s.Amount).HasPrecision(12, 2);

        builder.HasIndex(s => new { s.TenantId, s.State, s.MinIncome });
    }
}
