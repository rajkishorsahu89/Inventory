using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForPeriod;

// Exposes IPayrollRunRepository.GetCompletedItemsForPeriod to cross-module callers
// (PfEcrFileBuilder, in ERP.Api) via the same MediatR seam every cross-module
// document/file builder uses.
public record GetPayrollItemsForPeriodQuery(int PayPeriodMonth, int PayPeriodYear)
    : IRequest<IReadOnlyList<PayrollItemPfMonthDto>>;
