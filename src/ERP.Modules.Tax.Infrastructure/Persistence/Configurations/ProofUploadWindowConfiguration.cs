using ERP.Modules.Tax.Domain.ProofUploadWindows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class ProofUploadWindowConfiguration : IEntityTypeConfiguration<ProofUploadWindow>
{
    public void Configure(EntityTypeBuilder<ProofUploadWindow> builder)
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

        builder.Ignore(w => w.IsOpen);

        builder.HasIndex(w => new { w.TenantId, w.FinancialYearStartYear });

        builder.ToTable("ProofUploadWindows", "tax");
    }
}
