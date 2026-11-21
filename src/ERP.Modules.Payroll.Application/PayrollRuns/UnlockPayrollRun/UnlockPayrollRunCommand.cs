using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.UnlockPayrollRun;

public record UnlockPayrollRunCommand(Guid RunId) : IRequest;
