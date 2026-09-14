using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoansForEmployee;

public record GetLoansForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<LoanDto>>;
