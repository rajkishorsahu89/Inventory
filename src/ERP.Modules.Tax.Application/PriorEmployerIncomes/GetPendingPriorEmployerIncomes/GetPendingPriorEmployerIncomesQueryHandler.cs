using MediatR;

namespace ERP.Modules.Tax.Application.PriorEmployerIncomes.GetPendingPriorEmployerIncomes;

public class GetPendingPriorEmployerIncomesQueryHandler : IRequestHandler<GetPendingPriorEmployerIncomesQuery, IReadOnlyList<PriorEmployerIncomeDto>>
{
    private readonly IPriorEmployerIncomeReadService _readService;

    public GetPendingPriorEmployerIncomesQueryHandler(IPriorEmployerIncomeReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<PriorEmployerIncomeDto>> Handle(GetPendingPriorEmployerIncomesQuery request, CancellationToken cancellationToken)
        => _readService.GetPending(cancellationToken);
}
