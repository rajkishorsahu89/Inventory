using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.ApproveLoan;

public record ApproveLoanCommand(Guid LoanId) : IRequest;
