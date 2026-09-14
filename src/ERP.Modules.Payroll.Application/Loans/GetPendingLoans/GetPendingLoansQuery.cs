using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetPendingLoans;

public record GetPendingLoansQuery : IRequest<IReadOnlyList<LoanDto>>;
