using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.ApprovePayrollRun;

public record ApprovePayrollRunCommand(Guid PayrollRunId) : IRequest;
