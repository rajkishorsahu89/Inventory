using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoanById;

public record GetLoanByIdQuery(Guid Id) : IRequest<LoanDto?>;
