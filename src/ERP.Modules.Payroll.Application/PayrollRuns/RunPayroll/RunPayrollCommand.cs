using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.RunPayroll;

public record RunPayrollCommand(int PayPeriodMonth, int PayPeriodYear) : IRequest<Guid>;
