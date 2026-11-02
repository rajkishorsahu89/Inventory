namespace ERP.Modules.Payroll.Application.Loans;

// EmployeeId only — the read side never joins across DbContexts for a name;
// the frontend resolves it client-side against the HR employee list it already
// has loaded (see payroll-run-detail.component's employeeName() for precedent).
public record LoanDto(
    Guid Id,
    Guid EmployeeId,
    decimal PrincipalAmount,
    decimal MonthlyEmi,
    int TenureMonths,
    decimal InterestRateAnnual,
    string Purpose,
    string Status,
    DateTime RequestedAt,
    DateOnly? DisbursedOn,
    decimal OutstandingBalance);
