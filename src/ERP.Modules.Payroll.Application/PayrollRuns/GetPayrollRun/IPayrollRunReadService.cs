using ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public interface IPayrollRunReadService
{
    Task<PayrollRunDto?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PayrollRunSummaryDto>> GetAll(CancellationToken cancellationToken);
}
