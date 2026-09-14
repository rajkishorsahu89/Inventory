using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.RejectLoan;

public record RejectLoanCommand(Guid LoanId) : IRequest;
