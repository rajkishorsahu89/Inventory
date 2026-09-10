using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetPayslip;

public record GetPayslipQuery(Guid EmployeeId, Guid PayrollRunId) : IRequest<PayslipDto?>;
