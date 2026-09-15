using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForContributionPeriod;

// Exposes IPayrollRunRepository.GetCompletedItemsForContributionPeriod to
// cross-module callers (EsiReturnFileBuilder, in ERP.Api) via the same MediatR
// seam every cross-module document/file builder uses.
public record GetPayrollItemsForContributionPeriodQuery(int FinancialYearStartYear, int Half)
    : IRequest<IReadOnlyList<PayrollItemHalfDto>>;
