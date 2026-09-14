using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.RequestLoan;

public record RequestLoanCommand(Guid EmployeeId, decimal PrincipalAmount, decimal MonthlyEmi, string Purpose) : IRequest<Guid>;
