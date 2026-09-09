namespace ERP.Modules.Payroll.Domain.PayrollRuns;

public interface IPayrollRunRepository
{
    Task<PayrollRun?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsForPeriod(int payPeriodMonth, int payPeriodYear, CancellationToken cancellationToken);
    Task Add(PayrollRun payrollRun, CancellationToken cancellationToken);
}
