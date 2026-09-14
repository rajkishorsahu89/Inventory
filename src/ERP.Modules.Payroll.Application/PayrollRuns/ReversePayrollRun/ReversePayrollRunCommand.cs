using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.ReversePayrollRun;

public record ReversePayrollRunCommand(Guid PayrollRunId, string? Reason) : IRequest;
