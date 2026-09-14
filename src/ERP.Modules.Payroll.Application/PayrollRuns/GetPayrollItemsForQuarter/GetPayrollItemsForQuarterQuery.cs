using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForQuarter;

// Exposes IPayrollRunRepository.GetCompletedItemsForQuarter to cross-module callers
// (Form24QFileBuilder, in ERP.Api) via the same MediatR seam every cross-module
// document/file builder uses.
public record GetPayrollItemsForQuarterQuery(int FinancialYearStartYear, int Quarter)
    : IRequest<IReadOnlyList<PayrollItemQuarterDto>>;
