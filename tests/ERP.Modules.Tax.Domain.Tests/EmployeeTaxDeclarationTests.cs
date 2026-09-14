using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class EmployeeTaxDeclarationTests
{
    private static EmployeeTaxDeclaration Submit(decimal rentPaidAnnual = 180000m, bool isMetroCity = true)
        => EmployeeTaxDeclaration.Submit(Guid.NewGuid(), Guid.NewGuid(), 2025, rentPaidAnnual, isMetroCity);

    [Fact]
    public void Submit_WithValidData_CreatesInSubmittedStatus()
    {
        var declaration = Submit(180000m, true);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(180000m, declaration.RentPaidAnnual);
        Assert.True(declaration.IsMetroCity);
        Assert.Equal(2025, declaration.FinancialYearStartYear);
    }

    [Fact]
    public void Submit_WithNegativeRent_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(-1m));

    [Fact]
    public void Verify_FromSubmitted_Succeeds()
    {
        var declaration = Submit();
        var verifierId = Guid.NewGuid();

        declaration.Verify(verifierId);

        Assert.Equal(TaxDeclarationStatus.Verified, declaration.Status);
        Assert.Equal(verifierId, declaration.VerifiedBy);
        Assert.NotNull(declaration.VerifiedAt);
    }

    [Fact]
    public void Verify_AlreadyVerified_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => declaration.Verify(Guid.NewGuid()));
    }

    [Fact]
    public void Reject_FromSubmitted_Succeeds()
    {
        var declaration = Submit();
        var verifierId = Guid.NewGuid();

        declaration.Reject(verifierId, "Rent receipts don't match declared amount.");

        Assert.Equal(TaxDeclarationStatus.Rejected, declaration.Status);
        Assert.Equal(verifierId, declaration.RejectedBy);
        Assert.Equal("Rent receipts don't match declared amount.", declaration.RejectionReason);
    }

    [Fact]
    public void Reject_AlreadyVerified_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => declaration.Reject(Guid.NewGuid(), "too late"));
    }

    [Fact]
    public void AmendAndResubmit_FromRejected_ReturnsToSubmittedAndUpdatesFields()
    {
        var declaration = Submit(180000m, true);
        declaration.Reject(Guid.NewGuid(), "Needs more detail");

        declaration.AmendAndResubmit(200000m, false);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(200000m, declaration.RentPaidAnnual);
        Assert.False(declaration.IsMetroCity);
        Assert.Null(declaration.RejectedBy);
        Assert.Null(declaration.RejectedAt);
        Assert.Null(declaration.RejectionReason);
    }

    [Fact]
    public void AmendAndResubmit_FromSubmitted_ThrowsDomainException()
    {
        var declaration = Submit();

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(200000m, false));
    }

    [Fact]
    public void AmendAndResubmit_FromVerified_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(200000m, false));
    }

    [Fact]
    public void AmendAndResubmit_WithNegativeRent_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(-1m, true));
    }
}
