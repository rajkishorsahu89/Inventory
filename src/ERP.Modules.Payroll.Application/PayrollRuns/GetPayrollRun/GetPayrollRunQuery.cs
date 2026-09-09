using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public record GetPayrollRunQuery(Guid Id) : IRequest<PayrollRunDto?>;
