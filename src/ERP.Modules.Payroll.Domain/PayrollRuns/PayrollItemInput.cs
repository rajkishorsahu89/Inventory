namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// Replaces AddItem's growing positional-argument list — new payroll add-ons (loans,
// reimbursements, bonuses) extend this record with an optional, defaulted property
// instead of changing every existing call site's argument order.
public record PayrollItemInput
{
    public required Guid EmployeeId { get; init; }
    public required decimal Basic { get; init; }
    public required decimal Hra { get; init; }
    public required decimal SpecialAllowance { get; init; }
    public decimal LtaAllowance { get; init; }
    public decimal MobileAllowance { get; init; }
    public decimal PetrolAllowance { get; init; }
    public decimal DriverAllowance { get; init; }
    public decimal ProfessionalImprovementAllowance { get; init; }
    public decimal InternetAllowance { get; init; }
    public decimal MealAllowance { get; init; }
    public required decimal GrossPay { get; init; }
    public required decimal PfEmployeeContribution { get; init; }
    public required decimal PfEmployerContribution { get; init; }
    public required decimal PensionContribution { get; init; }

    // Optional, default 0 — same "existing call sites keep compiling" reasoning as
    // every other add-on below, even though these ride along with the mandatory PF
    // fields above (added a phase later, once PF ECR needed the figures as their
    // own columns). No NetPay impact, same as PfEmployerContribution/
    // PensionContribution.
    public decimal PfWage { get; init; }
    public decimal EdliContribution { get; init; }

    // Optional add-ons — default to "none this run" so every existing call site
    // keeps compiling unchanged. Employer share is record-only (no NetPay impact),
    // same as PfEmployerContribution/PensionContribution.
    public decimal EsiEmployeeDeduction { get; init; }
    public decimal EsiEmployerContribution { get; init; }

    public required decimal TaxDeducted { get; init; }

    // Optional, default 0 — same reasoning as TaxDeducted being required but this
    // not: an employee with no State set has nothing to compute, and most existing
    // call sites (tests) never set this.
    public decimal ProfessionalTaxDeducted { get; init; }

    // Optional add-ons — default to "none this run" so every existing call site
    // keeps compiling unchanged.
    public decimal LoanDeduction { get; init; }
    public Guid? LoanId { get; init; }

    // Non-taxable — a refund of the employee's own money, added to net pay after
    // tax and never folded into taxable income or the loan-affordability ceiling.
    public decimal ReimbursementAmount { get; init; }

    // Taxable — folded into GrossPay for the purposes of NetPay, and into
    // taxable income and the loan-affordability ceiling by the caller (the
    // Application layer computes tax and the loan cap using Gross + this value,
    // since Domain has no tax/loan calculation of its own).
    public decimal BonusAmount { get; init; }

    // Final-settlement-only — zero on every ordinary run. Non-taxable, added to
    // NetPay after tax like ReimbursementAmount, but (unlike ReimbursementAmount)
    // the caller DOES fold these into the loan-affordability ceiling for a
    // FinalSettlement run specifically — this is exit money being paid out in the
    // same run, reasonable to net an outstanding loan against.
    public decimal GratuityAmount { get; init; }
    public decimal LeaveEncashmentAmount { get; init; }

    // Loss of Pay — absent working days in the pay period, deducted at Basic/26
    // per day. Zero on any run where attendance data is unavailable.
    public int LopDays { get; init; }
    public decimal LopDeduction { get; init; }
}
