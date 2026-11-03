using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class TaxDeclarationWindowConfiguration : IEntityTypeConfiguration<TaxDeclarationWindow>
{
    public void Configure(EntityTypeBuilder<TaxDeclarationWindow> builder)
    {
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TenantId).IsRequired();
        builder.Property(w => w.FinancialYearStartYear).IsRequired();
        builder.Property(w => w.OpenedAt).IsRequired();
        builder.Property(w => w.OpenedBy).IsRequired();
        builder.Property(w => w.StartsAt).IsRequired();
        builder.Property(w => w.EndsAt).IsRequired();
        builder.Property(w => w.ClosedAt);
        builder.Property(w => w.ClosedBy);

        builder.HasIndex(w => new { w.TenantId, w.FinancialYearStartYear });

        builder.ToTable("TaxDeclarationWindows", "tax");
    }
}
