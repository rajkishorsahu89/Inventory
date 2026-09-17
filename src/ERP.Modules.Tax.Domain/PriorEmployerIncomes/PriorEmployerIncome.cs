using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Tax.Domain.PriorEmployerIncomes;

// One prior employer's income/TDS for one employee in one financial year — the
// input data TaxCalculationService needs to compute a mid-year joiner's tax on
// their COMBINED annual income rather than silently assuming zero income before
// they joined this org (see TaxCalculationService's Calculate/GetAnnualBreakup).
// Lives in the Tax module beside EmployeeTaxDeclaration, not HR's PriorEmployment
// (which is deliberately reference-only, has no FY dimension, and isn't trusted by
// any domain invariant). Unlike EmployeeTaxDeclaration, MULTIPLE rows per
// (Employee, FinancialYearStartYear) are allowed — a mid-year joiner can genuinely
// have had more than one prior employer in the same FY.
//
// No "Draft" status, same reasoning as EmployeeTaxDeclaration: Submit creates
// directly in Submitted. Editable only via AmendAndResubmit after a Rejected
// verdict. Only a Verified row ever affects tax.
public class PriorEmployerIncome : Entity
{
    public Guid EmployeeId { get; private set; }
    public int FinancialYearStartYear { get; private set; }
    public string EmployerName { get; private set; } = null!;
    public decimal IncomeEarned { get; private set; }
    public decimal TaxDeducted { get; private set; }
    public PriorEmployerIncomeStatus Status { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public Guid? RejectedBy { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private PriorEmployerIncome()
    {
        // EF Core
    }

    public static PriorEmployerIncome Submit(
        Guid tenantId, Guid employeeId, int financialYearStartYear, string employerName, decimal incomeEarned, decimal taxDeducted)
    {
        Validate(employerName, incomeEarned, taxDeducted);

        return new PriorEmployerIncome
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            FinancialYearStartYear = financialYearStartYear,
            EmployerName = employerName,
            IncomeEarned = incomeEarned,
            TaxDeducted = taxDeducted,
            Status = PriorEmployerIncomeStatus.Submitted,
            SubmittedAt = DateTime.UtcNow
        };
    }

    public void Verify(Guid verifierId)
    {
        if (Status != PriorEmployerIncomeStatus.Submitted)
            throw new DomainException($"This entry has already been {Status.ToString().ToLowerInvariant()}.");

        Status = PriorEmployerIncomeStatus.Verified;
        VerifiedBy = verifierId;
        VerifiedAt = DateTime.UtcNow;
    }

    public void Reject(Guid verifierId, string? reason)
    {
        if (Status != PriorEmployerIncomeStatus.Submitted)
            throw new DomainException($"This entry has already been {Status.ToString().ToLowerInvariant()}.");

        Status = PriorEmployerIncomeStatus.Rejected;
        RejectedBy = verifierId;
        RejectedAt = DateTime.UtcNow;
        RejectionReason = reason;
    }

    // The only way to edit an entry's figures — only once it's been rejected,
    // never while a decision is still pending (Submitted) or already locked in
    // (Verified). Puts it back in Submitted for another review pass.
    public void AmendAndResubmit(string employerName, decimal incomeEarned, decimal taxDeducted)
    {
        if (Status != PriorEmployerIncomeStatus.Rejected)
            throw new DomainException("Only a rejected entry can be amended and resubmitted.");

        Validate(employerName, incomeEarned, taxDeducted);

        EmployerName = employerName;
        IncomeEarned = incomeEarned;
        TaxDeducted = taxDeducted;
        Status = PriorEmployerIncomeStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
        RejectedBy = null;
        RejectedAt = null;
        RejectionReason = null;
    }

    private static void Validate(string employerName, decimal incomeEarned, decimal taxDeducted)
    {
        if (string.IsNullOrWhiteSpace(employerName))
            throw new DomainException("Employer name is required.");
        if (employerName.Length > 200)
            throw new DomainException("Employer name cannot exceed 200 characters.");
        if (incomeEarned < 0)
            throw new DomainException("Income earned cannot be negative.");
        if (taxDeducted < 0)
            throw new DomainException("Tax deducted cannot be negative.");
        if (taxDeducted > incomeEarned)
            throw new DomainException("Tax deducted cannot exceed income earned.");
    }
}
