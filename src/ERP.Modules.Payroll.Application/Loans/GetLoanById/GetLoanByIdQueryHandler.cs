using MediatR;

namespace ERP.Modules.Payroll.Application.Loans.GetLoanById;

public class GetLoanByIdQueryHandler : IRequestHandler<GetLoanByIdQuery, LoanDto?>
{
    private readonly ILoanReadService _readService;

    public GetLoanByIdQueryHandler(ILoanReadService readService)
    {
        _readService = readService;
    }

    public Task<LoanDto?> Handle(GetLoanByIdQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
