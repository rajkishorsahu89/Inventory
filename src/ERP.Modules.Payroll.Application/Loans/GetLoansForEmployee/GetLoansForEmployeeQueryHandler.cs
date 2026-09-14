using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoansForEmployee;

public class GetLoansForEmployeeQueryHandler : IRequestHandler<GetLoansForEmployeeQuery, IReadOnlyList<LoanDto>>
{
    private readonly ILoanReadService _loanReadService;

    public GetLoansForEmployeeQueryHandler(ILoanReadService loanReadService)
    {
        _loanReadService = loanReadService;
    }

    public Task<IReadOnlyList<LoanDto>> Handle(GetLoansForEmployeeQuery request, CancellationToken cancellationToken)
        => _loanReadService.GetForEmployee(request.EmployeeId, cancellationToken);
}
