using ERP.Modules.Payroll.Domain.PayrollRuns;
using MediatR;

namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollItemsForFinancialYear;

// Exposes IPayrollRunRepository.GetCompletedItemsForFinancialYear to cross-module
// callers (Form16PdfBuilder, in ERP.Api) via the same MediatR seam every other
// cross-module document builder uses (see PayslipPdfBuilder -> GetPayslipQuery) —
// ERP.Api never injects a module's Domain-layer repository directly.
public record GetPayrollItemsForFinancialYearQuery(Guid EmployeeId, int FinancialYearStartYear)
    : IRequest<IReadOnlyList<PayrollItemPeriodDto>>;
