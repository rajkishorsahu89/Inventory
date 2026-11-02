using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Loans;
using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoanRepaymentSchedule;

public class GetLoanRepaymentScheduleQueryHandler
    : IRequestHandler<GetLoanRepaymentScheduleQuery, IReadOnlyList<LoanRepaymentScheduleItemDto>>
{
    private readonly ILoanRepository _loanRepository;

    public GetLoanRepaymentScheduleQueryHandler(ILoanRepository loanRepository)
    {
        _loanRepository = loanRepository;
    }

    public async Task<IReadOnlyList<LoanRepaymentScheduleItemDto>> Handle(
        GetLoanRepaymentScheduleQuery request, CancellationToken cancellationToken)
    {
        var loan = await _loanRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Loan not found.");

        if (loan.DisbursedOn is null || loan.TenureMonths <= 0)
            return [];

        var items = new List<LoanRepaymentScheduleItemDto>(loan.TenureMonths);
        var balance = loan.PrincipalAmount;
        var monthlyRate = loan.InterestRateAnnual > 0 ? loan.InterestRateAnnual / 100m / 12m : 0m;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        for (var i = 1; i <= loan.TenureMonths; i++)
        {
            var dueDate = loan.DisbursedOn.Value.AddMonths(i);
            var interest = monthlyRate > 0 ? Math.Round(balance * monthlyRate, 2) : 0m;
            var principal = loan.MonthlyEmi - interest;
            if (principal > balance) principal = balance;
            balance = Math.Max(0, balance - principal);

            items.Add(new LoanRepaymentScheduleItemDto(
                InstallmentNumber: i,
                DueDate: dueDate,
                EmiAmount: loan.MonthlyEmi,
                PrincipalComponent: principal,
                OutstandingAfter: balance,
                Status: dueDate < today ? "Paid" : "Upcoming",
                PaidOn: null,
                PayrollRunId: null));
        }

        return items;
    }
}
