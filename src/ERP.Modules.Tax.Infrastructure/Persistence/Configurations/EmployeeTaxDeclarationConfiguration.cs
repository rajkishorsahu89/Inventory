using ERP.Modules.Tax.Domain.TaxDeclarations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class EmployeeTaxDeclarationConfiguration : IEntityTypeConfiguration<EmployeeTaxDeclaration>
{
    public void Configure(EntityTypeBuilder<EmployeeTaxDeclaration> builder)
    {
        builder.ToTable("EmployeeTaxDeclarations");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Regime).HasConversion<string>().HasMaxLength(10);
        builder.Property(d => d.RentPaidAnnual).HasPrecision(12, 2);
        builder.Property(d => d.PpfAmount).HasPrecision(12, 2);
        builder.Property(d => d.ElssAmount).HasPrecision(12, 2);
        builder.Property(d => d.LifeInsurancePremiumAmount).HasPrecision(12, 2);
        builder.Property(d => d.HomeLoanPrincipalAmount).HasPrecision(12, 2);
        builder.Property(d => d.TuitionFeesAmount).HasPrecision(12, 2);
        builder.Property(d => d.OtherSection80CAmount).HasPrecision(12, 2);
        builder.Property(d => d.Section80DSelfAndFamily).HasPrecision(12, 2);
        builder.Property(d => d.Section80DParents).HasPrecision(12, 2);
        builder.Property(d => d.HomeLoanInterestAmount).HasPrecision(12, 2);
        builder.Property(d => d.NpsContributionAmount).HasPrecision(12, 2);
        builder.Property(d => d.EducationLoanInterestAmount).HasPrecision(12, 2);
        builder.Property(d => d.Donation80GAmount).HasPrecision(12, 2);
        builder.Property(d => d.RejectionReason).HasMaxLength(500);

        builder.Ignore(d => d.Section80CAmount);
        builder.Ignore(d => d.Section24BDeduction);
        builder.Ignore(d => d.Section80CCD1BDeduction);
        builder.Ignore(d => d.Section80GDeduction);

        // One declaration per employee per financial year — amended in place via
        // AmendAndResubmit rather than ever inserting a second row for the same FY.
        builder.HasIndex(d => new { d.TenantId, d.EmployeeId, d.FinancialYearStartYear }).IsUnique();
    }
}
