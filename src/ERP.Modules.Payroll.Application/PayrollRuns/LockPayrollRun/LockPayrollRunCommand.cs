using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.LockPayrollRun;

public record LockPayrollRunCommand(Guid RunId) : IRequest;
