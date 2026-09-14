namespace ERP.Modules.Payroll.Domain.PayrollRuns;

// Per-employee sums across every Completed payroll run's PayrollItem within one
// financial year, used to compute annualized TDS via year-to-date actuals rather
// than a naive per-month projection. Deliberately narrow — only the four fields the
// tax engine actually needs — rather than exposing raw PayrollItem rows.
public record PayrollItemFinancialYearTotals(
    Guid EmployeeId,
    decimal GrossPay,
    decimal BonusAmount,
    decimal PfEmployeeContribution,
    decimal TaxDeducted);
