using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;

public record GetPayrollRunsQuery : IRequest<IReadOnlyList<PayrollRunSummaryDto>>;
