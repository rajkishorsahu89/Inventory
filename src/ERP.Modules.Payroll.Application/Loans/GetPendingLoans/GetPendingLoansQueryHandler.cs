using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetPendingLoans;

public class GetPendingLoansQueryHandler : IRequestHandler<GetPendingLoansQuery, IReadOnlyList<LoanDto>>
{
    private readonly ILoanReadService _loanReadService;

    public GetPendingLoansQueryHandler(ILoanReadService loanReadService)
    {
        _loanReadService = loanReadService;
    }

    public Task<IReadOnlyList<LoanDto>> Handle(GetPendingLoansQuery request, CancellationToken cancellationToken)
        => _loanReadService.GetPending(cancellationToken);
}
