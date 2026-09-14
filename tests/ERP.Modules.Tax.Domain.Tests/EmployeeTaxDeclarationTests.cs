using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class EmployeeTaxDeclarationTests
{
    private static EmployeeTaxDeclaration Submit(
        decimal rentPaidAnnual = 180000m, bool isMetroCity = true,
        decimal section80CAmount = 0m, decimal section80DSelfAndFamily = 0m, decimal section80DParents = 0m, TaxRegime regime = TaxRegime.Old)
        => EmployeeTaxDeclaration.Submit(
            Guid.NewGuid(), Guid.NewGuid(), 2025, rentPaidAnnual, isMetroCity,
            section80CAmount, section80DSelfAndFamily, section80DParents, regime);

    [Fact]
    public void Submit_WithValidData_CreatesInSubmittedStatus()
    {
        var declaration = Submit(180000m, true, 100000m, 20000m, 40000m, TaxRegime.Old);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(180000m, declaration.RentPaidAnnual);
        Assert.True(declaration.IsMetroCity);
        Assert.Equal(2025, declaration.FinancialYearStartYear);
        Assert.Equal(100000m, declaration.Section80CAmount);
        Assert.Equal(20000m, declaration.Section80DSelfAndFamily);
        Assert.Equal(40000m, declaration.Section80DParents);
        Assert.Equal(TaxRegime.Old, declaration.Regime);
    }

    [Fact]
    public void Submit_WithNegativeRent_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(-1m));

    [Fact]
    public void Submit_WithSection80COverCap_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(section80CAmount: 200000m));

    [Fact]
    public void Submit_WithSection80DSelfAndFamilyOverCap_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(section80DSelfAndFamily: 30000m));

    [Fact]
    public void Submit_WithSection80DParentsOverCap_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(section80DParents: 60000m));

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

        declaration.AmendAndResubmit(200000m, false, 150000m, 25000m, 50000m, TaxRegime.New);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(200000m, declaration.RentPaidAnnual);
        Assert.False(declaration.IsMetroCity);
        Assert.Equal(150000m, declaration.Section80CAmount);
        Assert.Equal(25000m, declaration.Section80DSelfAndFamily);
        Assert.Equal(50000m, declaration.Section80DParents);
        Assert.Equal(TaxRegime.New, declaration.Regime);
        Assert.Null(declaration.RejectedBy);
        Assert.Null(declaration.RejectedAt);
        Assert.Null(declaration.RejectionReason);
    }

    [Fact]
    public void AmendAndResubmit_FromSubmitted_ThrowsDomainException()
    {
        var declaration = Submit();

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(200000m, false, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_FromVerified_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(200000m, false, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_WithNegativeRent_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(-1m, true, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_WithSection80COverCap_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(180000m, true, 200000m, 0m, 0m, TaxRegime.Old));
    }
}
