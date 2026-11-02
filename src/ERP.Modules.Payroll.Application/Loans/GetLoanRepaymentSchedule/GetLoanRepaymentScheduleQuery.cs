using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoanRepaymentSchedule;

public record GetLoanRepaymentScheduleQuery(Guid Id) : IRequest<IReadOnlyList<LoanRepaymentScheduleItemDto>>;
