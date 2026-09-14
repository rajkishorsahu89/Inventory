using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoans;

public class GetLoansQueryHandler : IRequestHandler<GetLoansQuery, IReadOnlyList<LoanDto>>
{
    private readonly ILoanReadService _loanReadService;

    public GetLoansQueryHandler(ILoanReadService loanReadService)
    {
        _loanReadService = loanReadService;
    }

    public Task<IReadOnlyList<LoanDto>> Handle(GetLoansQuery request, CancellationToken cancellationToken)
        => _loanReadService.GetAll(cancellationToken);
}
