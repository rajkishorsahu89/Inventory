using ERP.Modules.Tax.Domain.TaxSlabs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class TaxSlabConfiguration : IEntityTypeConfiguration<TaxSlab>
{
    public void Configure(EntityTypeBuilder<TaxSlab> builder)
    {
        builder.ToTable("TaxSlabs");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Regime).HasConversion<string>().HasMaxLength(10);
        builder.Property(s => s.MinIncome).HasPrecision(12, 2);
        builder.Property(s => s.MaxIncome).HasPrecision(12, 2);
        builder.Property(s => s.Rate).HasPrecision(5, 4);

        builder.HasIndex(s => new { s.TenantId, s.FinancialYearStartYear, s.Regime, s.MinIncome });
    }
}
