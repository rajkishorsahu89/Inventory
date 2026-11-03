using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class TaxProofDocumentConfiguration : IEntityTypeConfiguration<TaxProofDocument>
{
    public void Configure(EntityTypeBuilder<TaxProofDocument> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.EmployeeId).IsRequired();
        builder.Property(d => d.FinancialYearStartYear).IsRequired();
        builder.Property(d => d.Category).IsRequired().HasMaxLength(50);
        builder.Property(d => d.FileName).IsRequired().HasMaxLength(260);
        builder.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(d => d.SizeBytes).IsRequired();
        builder.Property(d => d.FileContent).IsRequired();
        builder.Property(d => d.UploadedAt).IsRequired();
        builder.Property(d => d.UploadedBy).IsRequired();
        builder.Property(d => d.ReviewStatus).HasConversion<string>().IsRequired().HasMaxLength(20);
        builder.Property(d => d.ReviewedByUserId);
        builder.Property(d => d.ReviewedAt);
        builder.Property(d => d.RejectionNote).HasMaxLength(500);

        builder.HasIndex(d => new { d.TenantId, d.EmployeeId, d.FinancialYearStartYear });

        builder.ToTable("TaxProofDocuments", "tax");
    }
}
