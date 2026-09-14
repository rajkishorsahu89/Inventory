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
    // Statutory caps for FY2025-26 (Old Regime) — flat totals, not sub-type-
    // validated (e.g. 80C doesn't distinguish PPF vs ELSS vs life insurance). That
    // level of detail only matters for Form 16/24Q filing, which is out of scope.
    private const decimal Section80CCap = 150_000m;
    private const decimal Section80DSelfAndFamilyCap = 25_000m;
    private const decimal Section80DParentsCap = 50_000m;

    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public decimal RentPaidAnnual { get; private set; }
    public bool IsMetroCity { get; private set; }
    public decimal Section80CAmount { get; private set; }
    public decimal Section80DSelfAndFamily { get; private set; }
    public decimal Section80DParents { get; private set; }
    public TaxRegime Regime { get; private set; }
    public TaxDeclarationStatus Status { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public Guid? RejectedBy { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private EmployeeTaxDeclaration()
    {
        // EF Core
    }

    public static EmployeeTaxDeclaration Submit(
        Guid tenantId, Guid employeeId, int financialYearStartYear, decimal rentPaidAnnual, bool isMetroCity,
        decimal section80CAmount, decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime)
    {
        Validate(rentPaidAnnual, section80CAmount, section80DSelfAndFamily, section80DParents);

        return new EmployeeTaxDeclaration
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            RentPaidAnnual = rentPaidAnnual,
            IsMetroCity = isMetroCity,
            Section80CAmount = section80CAmount,
            Section80DSelfAndFamily = section80DSelfAndFamily,
            Section80DParents = section80DParents,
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
    public void AmendAndResubmit(
        decimal rentPaidAnnual, bool isMetroCity,
        decimal section80CAmount, decimal section80DSelfAndFamily, decimal section80DParents, TaxRegime regime)
    {
        if (Status != TaxDeclarationStatus.Rejected)
            throw new DomainException("Only a rejected declaration can be amended and resubmitted.");

        Validate(rentPaidAnnual, section80CAmount, section80DSelfAndFamily, section80DParents);

        RentPaidAnnual = rentPaidAnnual;
        IsMetroCity = isMetroCity;
        Section80CAmount = section80CAmount;
        Section80DSelfAndFamily = section80DSelfAndFamily;
        Section80DParents = section80DParents;
        Regime = regime;
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        RejectedBy = null;
        RejectedAt = null;
        RejectionReason = null;
    }

    private static void Validate(decimal rentPaidAnnual, decimal section80CAmount, decimal section80DSelfAndFamily, decimal section80DParents)
    {
        if (rentPaidAnnual < 0)
            throw new DomainException("Rent paid cannot be negative.");
        if (section80CAmount is < 0 or > Section80CCap)
            throw new DomainException($"Section 80C amount must be between 0 and {Section80CCap:N0}.");
        if (section80DSelfAndFamily is < 0 or > Section80DSelfAndFamilyCap)
            throw new DomainException($"Section 80D (self and family) amount must be between 0 and {Section80DSelfAndFamilyCap:N0}.");
        if (section80DParents is < 0 or > Section80DParentsCap)
            throw new DomainException($"Section 80D (parents) amount must be between 0 and {Section80DParentsCap:N0}.");
    }
}
