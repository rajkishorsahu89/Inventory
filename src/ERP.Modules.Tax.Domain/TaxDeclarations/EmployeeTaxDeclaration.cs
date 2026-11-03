using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Domain.TaxDeclarations;

// One employee's investment/rent declaration for one financial year — the input
// data TaxCalculationService needs for HRA exemption, Section 80C/80D deductions,
// and regime choice. Lives in the Tax module, not Payroll: it's tax-law input data
// consumed by TaxCalculationService, and Payroll already depends on Tax (via
// ITaxCalculationService), never the reverse.
//
// No "Draft" status: unlike a multi-step form, there's nothing to save without
// submitting yet, so Submit creates directly in Submitted — mirroring
// ReimbursementClaim.Submit's shape. Editable only via AmendAndResubmit after a
// Rejected verdict, not while a decision is still pending.
public class EmployeeTaxDeclaration : Entity
{
    // Statutory caps for FY2025-26 (Old Regime).
    private const decimal Section80CCap = 150_000m;
    private const decimal Section80DSelfAndFamilyCap = 25_000m;
    private const decimal Section80DParentsCap = 50_000m;
    private const decimal Section24BCap = 200_000m;
    private const decimal Section80CCD1BCap = 50_000m;

    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public decimal RentPaidAnnual { get; private set; }
    public bool IsMetroCity { get; private set; }

    // Section 80C, itemized (confirmed scope: PPF/ELSS/Life Insurance/Home Loan
    // Principal/Tuition Fees/Other) — unlike the two Section 80D caps below, these
    // are NOT individually or in-aggregate capped at declaration time. Someone can
    // genuinely have invested more than the statutory deduction limit across
    // instruments; what's capped is the DEDUCTION (Section80CAmount below), not
    // what they're allowed to declare having invested.
    public decimal PpfAmount { get; private set; }
    public decimal ElssAmount { get; private set; }
    public decimal LifeInsurancePremiumAmount { get; private set; }
    public decimal HomeLoanPrincipalAmount { get; private set; }
    public decimal TuitionFeesAmount { get; private set; }
    public decimal OtherSection80CAmount { get; private set; }

    public decimal Section80DSelfAndFamily { get; private set; }
    public decimal Section80DParents { get; private set; }

    // Section 24B: home loan interest deduction (capped at 2,00,000 for self-occupied)
    public decimal HomeLoanInterestAmount { get; private set; }
    // Section 80CCD(1B): additional NPS contribution (capped at 50,000; allowed under both regimes)
    public decimal NpsContributionAmount { get; private set; }
    // Section 80E: education loan interest deduction (no statutory cap)
    public decimal EducationLoanInterestAmount { get; private set; }
    // Section 80G: donations to approved funds (50% of declared amount deductible)
    public decimal Donation80GAmount { get; private set; }

    public TaxRegime Regime { get; private set; }
    public TaxDeclarationStatus Status { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public Guid? RejectedBy { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public decimal Section80CAmount => Math.Min(
        PpfAmount + ElssAmount + LifeInsurancePremiumAmount + HomeLoanPrincipalAmount + TuitionFeesAmount + OtherSection80CAmount,
        Section80CCap);

    public decimal Section24BDeduction => Math.Min(HomeLoanInterestAmount, Section24BCap);
    public decimal Section80CCD1BDeduction => Math.Min(NpsContributionAmount, Section80CCD1BCap);
    public decimal Section80GDeduction => Donation80GAmount * 0.5m;

    private EmployeeTaxDeclaration()
    {
        // EF Core
    }

    public static EmployeeTaxDeclaration SaveDraft(
        Guid tenantId, Guid employeeId, int financialYearStartYear, decimal rentPaidAnnual, bool isMetroCity,
        decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount, decimal homeLoanPrincipalAmount,
        decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime,
        decimal homeLoanInterestAmount = 0, decimal npsContributionAmount = 0,
        decimal educationLoanInterestAmount = 0, decimal donation80GAmount = 0)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            RentPaidAnnual = rentPaidAnnual,
            IsMetroCity = isMetroCity,
            PpfAmount = ppfAmount,
            ElssAmount = elssAmount,
            LifeInsurancePremiumAmount = lifeInsurancePremiumAmount,
            HomeLoanPrincipalAmount = homeLoanPrincipalAmount,
            TuitionFeesAmount = tuitionFeesAmount,
            OtherSection80CAmount = otherSection80CAmount,
            Section80DSelfAndFamily = section80DSelfAndFamily,
            Section80DParents = section80DParents,
            HomeLoanInterestAmount = homeLoanInterestAmount,
            NpsContributionAmount = npsContributionAmount,
            EducationLoanInterestAmount = educationLoanInterestAmount,
            Donation80GAmount = donation80GAmount,
            Regime = regime,
            Status = TaxDeclarationStatus.Draft,
            SubmittedAt = DateTime.UtcNow,
        };

    public void UpdateDraft(
        decimal rentPaidAnnual, bool isMetroCity,
        decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount, decimal homeLoanPrincipalAmount,
        decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime,
        decimal homeLoanInterestAmount = 0, decimal npsContributionAmount = 0,
        decimal educationLoanInterestAmount = 0, decimal donation80GAmount = 0)
    {
        if (Status != TaxDeclarationStatus.Draft)
            throw new DomainException("Only a draft declaration can be updated this way.");
        RentPaidAnnual = rentPaidAnnual; IsMetroCity = isMetroCity;
        PpfAmount = ppfAmount; ElssAmount = elssAmount;
        LifeInsurancePremiumAmount = lifeInsurancePremiumAmount;
        HomeLoanPrincipalAmount = homeLoanPrincipalAmount;
        TuitionFeesAmount = tuitionFeesAmount; OtherSection80CAmount = otherSection80CAmount;
        Section80DSelfAndFamily = section80DSelfAndFamily; Section80DParents = section80DParents;
        HomeLoanInterestAmount = homeLoanInterestAmount; NpsContributionAmount = npsContributionAmount;
        EducationLoanInterestAmount = educationLoanInterestAmount; Donation80GAmount = donation80GAmount;
        Regime = regime;
    }

    public void SubmitFromDraft()
    {
        if (Status != TaxDeclarationStatus.Draft)
            throw new DomainException("Only a draft declaration can be submitted this way.");
        Validate(
            RentPaidAnnual, PpfAmount, ElssAmount, LifeInsurancePremiumAmount, HomeLoanPrincipalAmount,
            TuitionFeesAmount, OtherSection80CAmount, Section80DSelfAndFamily, Section80DParents,
            HomeLoanInterestAmount, NpsContributionAmount, EducationLoanInterestAmount, Donation80GAmount);
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
    }

    public static EmployeeTaxDeclaration Submit(
        Guid tenantId, Guid employeeId, int financialYearStartYear, decimal rentPaidAnnual, bool isMetroCity,
        decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount, decimal homeLoanPrincipalAmount,
        decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime,
        decimal homeLoanInterestAmount = 0, decimal npsContributionAmount = 0,
        decimal educationLoanInterestAmount = 0, decimal donation80GAmount = 0)
    {
        Validate(
            rentPaidAnnual, ppfAmount, elssAmount, lifeInsurancePremiumAmount, homeLoanPrincipalAmount,
            tuitionFeesAmount, otherSection80CAmount, section80DSelfAndFamily, section80DParents,
            homeLoanInterestAmount, npsContributionAmount, educationLoanInterestAmount, donation80GAmount);

        return new EmployeeTaxDeclaration
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            RentPaidAnnual = rentPaidAnnual,
            IsMetroCity = isMetroCity,
            PpfAmount = ppfAmount,
            ElssAmount = elssAmount,
            LifeInsurancePremiumAmount = lifeInsurancePremiumAmount,
            HomeLoanPrincipalAmount = homeLoanPrincipalAmount,
            TuitionFeesAmount = tuitionFeesAmount,
            OtherSection80CAmount = otherSection80CAmount,
            Section80DSelfAndFamily = section80DSelfAndFamily,
            Section80DParents = section80DParents,
            HomeLoanInterestAmount = homeLoanInterestAmount,
            NpsContributionAmount = npsContributionAmount,
            EducationLoanInterestAmount = educationLoanInterestAmount,
            Donation80GAmount = donation80GAmount,
            Regime = regime,
            Status = TaxDeclarationStatus.Submitted,
            SubmittedAt = DateTime.UtcNow
        };
    }

    public void Verify(Guid verifierId)
    {
        if (Status != TaxDeclarationStatus.Submitted)
            throw new DomainException($"This declaration has already been {Status.ToString().ToLowerInvariant()}.");

        Status = TaxDeclarationStatus.Verified;
        VerifiedBy = verifierId;
        VerifiedAt = DateTime.UtcNow;
    }

    public void Reject(Guid verifierId, string? reason)
    {
        if (Status != TaxDeclarationStatus.Submitted)
            throw new DomainException($"This declaration has already been {Status.ToString().ToLowerInvariant()}.");

        Status = TaxDeclarationStatus.Rejected;
        RejectedBy = verifierId;
        RejectedAt = DateTime.UtcNow;
        RejectionReason = reason;
    }

    // The only way to edit a declaration's figures — only once it's been rejected,
    // never while a decision is still pending (Submitted) or already locked in
    // (Verified). Puts it back in Submitted for another review pass.
    // Allows updating values for a Submitted-but-not-yet-verified declaration.
    public void AmendSubmitted(
        decimal rentPaidAnnual, bool isMetroCity,
        decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount, decimal homeLoanPrincipalAmount,
        decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime,
        decimal homeLoanInterestAmount = 0, decimal npsContributionAmount = 0,
        decimal educationLoanInterestAmount = 0, decimal donation80GAmount = 0)
    {
        if (Status != TaxDeclarationStatus.Submitted)
            throw new DomainException("AmendSubmitted is only for declarations awaiting review.");
        Validate(
            rentPaidAnnual, ppfAmount, elssAmount, lifeInsurancePremiumAmount, homeLoanPrincipalAmount,
            tuitionFeesAmount, otherSection80CAmount, section80DSelfAndFamily, section80DParents,
            homeLoanInterestAmount, npsContributionAmount, educationLoanInterestAmount, donation80GAmount);
        RentPaidAnnual = rentPaidAnnual; IsMetroCity = isMetroCity;
        PpfAmount = ppfAmount; ElssAmount = elssAmount;
        LifeInsurancePremiumAmount = lifeInsurancePremiumAmount;
        HomeLoanPrincipalAmount = homeLoanPrincipalAmount;
        TuitionFeesAmount = tuitionFeesAmount; OtherSection80CAmount = otherSection80CAmount;
        Section80DSelfAndFamily = section80DSelfAndFamily; Section80DParents = section80DParents;
        HomeLoanInterestAmount = homeLoanInterestAmount; NpsContributionAmount = npsContributionAmount;
        EducationLoanInterestAmount = educationLoanInterestAmount; Donation80GAmount = donation80GAmount;
        Regime = regime;
        SubmittedAt = DateTime.UtcNow;
    }

    public void AmendAndResubmit(  // only from Rejected
        decimal rentPaidAnnual, bool isMetroCity,
        decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount, decimal homeLoanPrincipalAmount,
        decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime,
        decimal homeLoanInterestAmount = 0, decimal npsContributionAmount = 0,
        decimal educationLoanInterestAmount = 0, decimal donation80GAmount = 0)
    {
        if (Status != TaxDeclarationStatus.Rejected)
            throw new DomainException("Only a rejected declaration can be amended and resubmitted.");

        Validate(
            rentPaidAnnual, ppfAmount, elssAmount, lifeInsurancePremiumAmount, homeLoanPrincipalAmount,
            tuitionFeesAmount, otherSection80CAmount, section80DSelfAndFamily, section80DParents,
            homeLoanInterestAmount, npsContributionAmount, educationLoanInterestAmount, donation80GAmount);

        RentPaidAnnual = rentPaidAnnual;
        IsMetroCity = isMetroCity;
        PpfAmount = ppfAmount;
        ElssAmount = elssAmount;
        LifeInsurancePremiumAmount = lifeInsurancePremiumAmount;
        HomeLoanPrincipalAmount = homeLoanPrincipalAmount;
        TuitionFeesAmount = tuitionFeesAmount;
        OtherSection80CAmount = otherSection80CAmount;
        Section80DSelfAndFamily = section80DSelfAndFamily;
        Section80DParents = section80DParents;
        HomeLoanInterestAmount = homeLoanInterestAmount;
        NpsContributionAmount = npsContributionAmount;
        EducationLoanInterestAmount = educationLoanInterestAmount;
        Donation80GAmount = donation80GAmount;
        Regime = regime;
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        RejectedBy = null;
        RejectedAt = null;
        RejectionReason = null;
    }

    private static void Validate(
        decimal rentPaidAnnual, decimal ppfAmount, decimal elssAmount, decimal lifeInsurancePremiumAmount,
        decimal homeLoanPrincipalAmount, decimal tuitionFeesAmount, decimal otherSection80CAmount,
        decimal section80DSelfAndFamily, decimal section80DParents,
        decimal homeLoanInterestAmount, decimal npsContributionAmount,
        decimal educationLoanInterestAmount, decimal donation80GAmount)
    {
        if (rentPaidAnnual < 0) throw new DomainException("Rent paid cannot be negative.");
        if (ppfAmount < 0) throw new DomainException("PPF amount cannot be negative.");
        if (elssAmount < 0) throw new DomainException("ELSS amount cannot be negative.");
        if (lifeInsurancePremiumAmount < 0) throw new DomainException("Life insurance premium cannot be negative.");
        if (homeLoanPrincipalAmount < 0) throw new DomainException("Home loan principal cannot be negative.");
        if (tuitionFeesAmount < 0) throw new DomainException("Tuition fees cannot be negative.");
        if (otherSection80CAmount < 0) throw new DomainException("Other Section 80C amount cannot be negative.");
        if (section80DSelfAndFamily is < 0 or > Section80DSelfAndFamilyCap)
            throw new DomainException($"Section 80D (self and family) amount must be between 0 and {Section80DSelfAndFamilyCap:N0}.");
        if (section80DParents is < 0 or > Section80DParentsCap)
            throw new DomainException($"Section 80D (parents) amount must be between 0 and {Section80DParentsCap:N0}.");
        if (homeLoanInterestAmount < 0) throw new DomainException("Home loan interest cannot be negative.");
        if (npsContributionAmount < 0) throw new DomainException("NPS contribution cannot be negative.");
        if (educationLoanInterestAmount < 0) throw new DomainException("Education loan interest cannot be negative.");
        if (donation80GAmount < 0) throw new DomainException("Donation amount cannot be negative.");
    }
}
