using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class EmployeeTaxDeclarationTests
{
    private static EmployeeTaxDeclaration Submit(
        decimal rentPaidAnnual = 180000m, bool isMetroCity = true,
        decimal ppfAmount = 0m, decimal elssAmount = 0m, decimal lifeInsurancePremiumAmount = 0m,
        decimal homeLoanPrincipalAmount = 0m, decimal tuitionFeesAmount = 0m, decimal otherSection80CAmount = 0m,
        decimal section80DSelfAndFamily = 0m, decimal section80DParents = 0m, TaxRegime regime = TaxRegime.Old)
        => EmployeeTaxDeclaration.Submit(
            Guid.NewGuid(), Guid.NewGuid(), 2025, rentPaidAnnual, isMetroCity,
            ppfAmount, elssAmount, lifeInsurancePremiumAmount, homeLoanPrincipalAmount, tuitionFeesAmount, otherSection80CAmount,
            section80DSelfAndFamily, section80DParents, regime);

    [Fact]
    public void Submit_WithValidData_CreatesInSubmittedStatus()
    {
        var declaration = Submit(
            180000m, true, ppfAmount: 50000m, elssAmount: 30000m, lifeInsurancePremiumAmount: 20000m,
            section80DSelfAndFamily: 20000m, section80DParents: 40000m, regime: TaxRegime.Old);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(180000m, declaration.RentPaidAnnual);
        Assert.True(declaration.IsMetroCity);
        Assert.Equal(2025, declaration.FinancialYearStartYear);
        Assert.Equal(50000m, declaration.PpfAmount);
        Assert.Equal(30000m, declaration.ElssAmount);
        Assert.Equal(20000m, declaration.LifeInsurancePremiumAmount);
        Assert.Equal(100000m, declaration.Section80CAmount);
        Assert.Equal(20000m, declaration.Section80DSelfAndFamily);
        Assert.Equal(40000m, declaration.Section80DParents);
        Assert.Equal(TaxRegime.Old, declaration.Regime);
    }

    [Fact]
    public void Section80CAmount_SumUnderCap_ReturnsSumUnchanged()
    {
        var declaration = Submit(ppfAmount: 40000m, elssAmount: 30000m, lifeInsurancePremiumAmount: 20000m);

        Assert.Equal(90000m, declaration.Section80CAmount);
    }

    [Fact]
    public void Section80CAmount_SumExceedsCap_IsCappedAt150000()
    {
        // A real employee can genuinely invest more than the statutory cap across
        // instruments — the DEDUCTION caps at 150000, the declaration itself
        // doesn't need to (and shouldn't) reject a truthful higher total.
        var declaration = Submit(ppfAmount: 100000m, elssAmount: 100000m);

        Assert.Equal(200000m, declaration.PpfAmount + declaration.ElssAmount);
        Assert.Equal(150000m, declaration.Section80CAmount);
    }

    [Fact]
    public void Section80CAmount_AllSixCategoriesCombine()
    {
        var declaration = Submit(
            ppfAmount: 10000m, elssAmount: 10000m, lifeInsurancePremiumAmount: 10000m,
            homeLoanPrincipalAmount: 10000m, tuitionFeesAmount: 10000m, otherSection80CAmount: 10000m);

        Assert.Equal(60000m, declaration.Section80CAmount);
    }

    [Fact]
    public void Submit_WithNegativeRent_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(-1m));

    [Fact]
    public void Submit_WithNegativePpf_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(ppfAmount: -1m));

    [Fact]
    public void Submit_WithNegativeElss_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(elssAmount: -1m));

    [Fact]
    public void Submit_WithNegativeLifeInsurancePremium_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(lifeInsurancePremiumAmount: -1m));

    [Fact]
    public void Submit_WithNegativeHomeLoanPrincipal_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(homeLoanPrincipalAmount: -1m));

    [Fact]
    public void Submit_WithNegativeTuitionFees_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(tuitionFeesAmount: -1m));

    [Fact]
    public void Submit_WithNegativeOtherSection80C_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Submit(otherSection80CAmount: -1m));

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
        var declaration = Submit(180000m, true, ppfAmount: 50000m);
        declaration.Reject(Guid.NewGuid(), "Needs more detail");

        declaration.AmendAndResubmit(
            200000m, false, ppfAmount: 60000m, elssAmount: 40000m, lifeInsurancePremiumAmount: 20000m,
            homeLoanPrincipalAmount: 10000m, tuitionFeesAmount: 10000m, otherSection80CAmount: 10000m,
            section80DSelfAndFamily: 25000m, section80DParents: 50000m, regime: TaxRegime.New);

        Assert.Equal(TaxDeclarationStatus.Submitted, declaration.Status);
        Assert.Equal(200000m, declaration.RentPaidAnnual);
        Assert.False(declaration.IsMetroCity);
        Assert.Equal(60000m, declaration.PpfAmount);
        Assert.Equal(40000m, declaration.ElssAmount);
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

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(
            200000m, false, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_FromVerified_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Verify(Guid.NewGuid());

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(
            200000m, false, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_WithNegativeRent_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(
            -1m, true, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, TaxRegime.Old));
    }

    [Fact]
    public void AmendAndResubmit_WithNegativePpf_ThrowsDomainException()
    {
        var declaration = Submit();
        declaration.Reject(Guid.NewGuid(), "reason");

        Assert.Throws<DomainException>(() => declaration.AmendAndResubmit(
            180000m, true, -1m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, TaxRegime.Old));
    }
}
