using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Tax.Domain.TaxDeclarations;

// One employee's investment/rent declaration for one financial year — the input
// data TaxCalculationService needs for HRA exemption (this phase) and, later,
// Section 80C/80D deductions and regime choice (same entity, extended fields — see
// its own future migration rather than a second entity). Lives in the Tax module,
// not Payroll: it's tax-law input data consumed by TaxCalculationService, and
// Payroll already depends on Tax (via ITaxCalculationService), never the reverse.
//
// No "Draft" status: unlike a multi-step form, there's nothing to save without
// submitting yet, so Submit creates directly in Submitted — mirroring
// ReimbursementClaim.Submit's shape. Editable only via AmendAndResubmit after a
// Rejected verdict, not while a decision is still pending.
public class EmployeeTaxDeclaration : Entity
{
    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public decimal RentPaidAnnual { get; private set; }
    public bool IsMetroCity { get; private set; }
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
        Guid tenantId, Guid employeeId, int financialYearStartYear, decimal rentPaidAnnual, bool isMetroCity)
    {
        Validate(rentPaidAnnual);

        return new EmployeeTaxDeclaration
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            RentPaidAnnual = rentPaidAnnual,
            IsMetroCity = isMetroCity,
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
    public void AmendAndResubmit(decimal rentPaidAnnual, bool isMetroCity)
    {
        if (Status != TaxDeclarationStatus.Rejected)
            throw new DomainException("Only a rejected declaration can be amended and resubmitted.");

        Validate(rentPaidAnnual);

        RentPaidAnnual = rentPaidAnnual;
        IsMetroCity = isMetroCity;
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        RejectedBy = null;
        RejectedAt = null;
        RejectionReason = null;
    }

    private static void Validate(decimal rentPaidAnnual)
    {
        if (rentPaidAnnual < 0)
            throw new DomainException("Rent paid cannot be negative.");
    }
}
