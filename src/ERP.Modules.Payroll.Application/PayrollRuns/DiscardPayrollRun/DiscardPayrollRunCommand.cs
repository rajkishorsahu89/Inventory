using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.DiscardPayrollRun;

public record DiscardPayrollRunCommand(Guid PayrollRunId) : IRequest;
