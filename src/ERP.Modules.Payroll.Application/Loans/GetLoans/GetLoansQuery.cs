using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoans;

public record GetLoansQuery : IRequest<IReadOnlyList<LoanDto>>;
