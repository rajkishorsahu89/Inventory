namespace ERP.Modules.Payroll.Application.Payslips;

public interface IPayslipReadService
{
    Task<IReadOnlyList<PayslipSummaryDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    // Scoped to a specific employeeId, not just a payrollRunId — this is how
    // ownership is enforced structurally for ESS access (an employee can only
    // ever ask for their own item within a run), rather than fetching everything
    // and checking membership afterwards.
    Task<PayslipDto?> GetForEmployeeAndRun(Guid employeeId, Guid payrollRunId, CancellationToken cancellationToken);

    // All completed/reversed payslips for the employee in the given FY — used to sum YTD figures for the PDF.
    Task<IReadOnlyList<PayslipDto>> GetAllForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken);
}
