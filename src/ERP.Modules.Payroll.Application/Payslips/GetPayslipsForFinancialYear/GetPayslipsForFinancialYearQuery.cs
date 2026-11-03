using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetPayslipsForFinancialYear;

public record GetPayslipsForFinancialYearQuery(Guid EmployeeId, int FinancialYearStartYear)
    : IRequest<IReadOnlyList<PayslipDto>>;
