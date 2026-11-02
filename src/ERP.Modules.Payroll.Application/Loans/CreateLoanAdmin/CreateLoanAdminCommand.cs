using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.CreateLoanAdmin;

public record CreateLoanAdminCommand(
    Guid EmployeeId,
    decimal PrincipalAmount,
    decimal MonthlyEmi,
    int TenureMonths,
    decimal InterestRateAnnual,
    string Purpose,
    DateOnly DisbursedOn) : IRequest<Guid>;
