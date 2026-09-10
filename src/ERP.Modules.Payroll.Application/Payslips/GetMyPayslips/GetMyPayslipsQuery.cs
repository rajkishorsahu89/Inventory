using MediatR;

namespace ERP.Modules.Payroll.Application.Payslips.GetMyPayslips;

public record GetMyPayslipsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<PayslipSummaryDto>>;
