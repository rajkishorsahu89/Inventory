using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.SimulatePayrollRun;

public record SimulatePayrollRunQuery(
    int PayPeriodMonth,
    int PayPeriodYear,
    PayrollRunType RunType = PayrollRunType.Regular,
    IReadOnlyList<Guid>? EmployeeIds = null) : IRequest<IReadOnlyList<PayrollSimulationItemDto>>;
