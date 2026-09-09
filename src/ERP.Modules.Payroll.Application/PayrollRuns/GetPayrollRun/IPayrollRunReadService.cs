namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public interface IPayrollRunReadService
{
    Task<PayrollRunDto?> GetById(Guid id, CancellationToken cancellationToken);
}
