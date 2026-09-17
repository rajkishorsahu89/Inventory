using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class PriorEmployerIncomeTests
{
    private static PriorEmployerIncome Submit(
        string employerName = "Acme Corp", decimal incomeEarned = 300000m, decimal taxDeducted = 15000m)
        => PriorEmployerIncome.Submit(Guid.NewGuid(), Guid.NewGuid(), 2025, employerName, incomeEarned, taxDeducted);

    [Fact]
    public void Submit_WithValidData_CreatesInSubmittedStatus()
    {
        var entry = Submit("Acme Corp", 300000m, 15000m);

        Assert.Equal(PriorEmployerIncomeStatus.Submitted, entry.Status);
        Assert.Equal("Acme Corp", entry.EmployerName);
        Assert.Equal(2025, entry.FinancialYearStartYear);
        Assert.Equal(300000m, entry.IncomeEarned);
        Assert.Equal(15000m, entry.TaxDeducted);
    }

    [Fact]
    public void Submit_WithBlankEmployerName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(employerName: "  "));

    [Fact]
    public void Submit_WithTooLongEmployerName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(employerName: new string('a', 201)));

    [Fact]
    public void Submit_WithNegativeIncome_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(incomeEarned: -1m));

    [Fact]
    public void Submit_WithNegativeTaxDeducted_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(taxDeducted: -1m));

    [Fact]
    public void Submit_WithTaxDeductedExceedingIncome_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(incomeEarned: 10000m, taxDeducted: 20000m));

    [Fact]
    public void Verify_FromSubmitted_Succeeds()
    {
        var entry = Submit();
        var verifierId = Guid.NewGuid();

        entry.Verify(verifierId);

        Assert.Equal(PriorEmployerIncomeStatus.Verified, entry.Status);
        Assert.Equal(verifierId, entry.VerifiedBy);
        Assert.NotNull(entry.VerifiedAt);
    }

    [Fact]
    public void Verify_AlreadyVerified_ThrowsDomainException()
    {
        var entry = Submit();
        entry.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => entry.Verify(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_FromSubmitted_Succeeds()
    {
        var entry = Submit();
        var verifierId = Guid.NewGuid();

        entry.Reject(verifierId, "Payslip doesn't match declared amount.");

        Assert.Equal(PriorEmployerIncomeStatus.Rejected, entry.Status);
        Assert.Equal(verifierId, entry.RejectedBy);
        Assert.Equal("Payslip doesn't match declared amount.", entry.RejectionReason);
    }

    [Fact]
    public void Reject_AlreadyVerified_ThrowsDomainException()
    {
        var entry = Submit();
        entry.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => entry.Reject(Guid.NewGuid(), "too late"));
    }

    [Fact]
    public void AmendAndResubmit_FromRejected_ReturnsToSubmittedAndUpdatesFields()
    {
        var entry = Submit("Acme Corp", 300000m, 15000m);
        entry.Reject(Guid.NewGuid(), "Needs more detail");

        entry.AmendAndResubmit("Globex Inc", 400000m, 25000m);

        Assert.Equal(PriorEmployerIncomeStatus.Submitted, entry.Status);
        Assert.Equal("Globex Inc", entry.EmployerName);
        Assert.Equal(400000m, entry.IncomeEarned);
        Assert.Equal(25000m, entry.TaxDeducted);
        Assert.Null(entry.RejectedBy);
        Assert.Null(entry.RejectedAt);
        Assert.Null(entry.RejectionReason);
    }

    [Fact]
    public void AmendAndResubmit_FromSubmitted_ThrowsDomainException()
    {
        var entry = Submit();

        Assert.Throws<DomainException>(() => entry.AmendAndResubmit("Globex Inc", 400000m, 25000m));
    }

    [Fact]
    public void AmendAndResubmit_FromVerified_ThrowsDomainException()
    {
        var entry = Submit();
        entry.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => entry.AmendAndResubmit("Globex Inc", 400000m, 25000m));
    }

    [Fact]
    public void AmendAndResubmit_WithTaxDeductedExceedingIncome_ThrowsDomainException()
    {
        var entry = Submit();
        entry.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => entry.AmendAndResubmit("Globex Inc", 10000m, 20000m));
    }
}
