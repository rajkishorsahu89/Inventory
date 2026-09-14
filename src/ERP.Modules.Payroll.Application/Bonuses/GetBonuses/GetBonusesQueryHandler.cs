using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GetBonuses;

public class GetBonusesQueryHandler : IRequestHandler<GetBonusesQuery, IReadOnlyList<BonusDto>>
{
    private readonly IBonusReadService _readService;

    public GetBonusesQueryHandler(IBonusReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<BonusDto>> Handle(GetBonusesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
