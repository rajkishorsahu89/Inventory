using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class EmployeeProofSubmissionConfiguration : IEntityTypeConfiguration<EmployeeProofSubmission>
{
    public void Configure(EntityTypeBuilder<EmployeeProofSubmission> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.EmployeeId).IsRequired();
        builder.Property(s => s.FinancialYearStartYear).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().IsRequired().HasMaxLength(30);
        builder.Property(s => s.SubmittedAt);
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Property(s => s.ReviewedByUserId);
        builder.Property(s => s.ReviewedAt);
        builder.Property(s => s.ReviewNotes).HasMaxLength(1000);

        builder.HasIndex(s => new { s.TenantId, s.EmployeeId, s.FinancialYearStartYear }).IsUnique();

        builder.ToTable("EmployeeProofSubmissions", "tax");
    }
}
