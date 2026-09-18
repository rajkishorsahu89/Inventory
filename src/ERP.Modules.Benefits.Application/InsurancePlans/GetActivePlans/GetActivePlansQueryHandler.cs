using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.GetActivePlans;

public class GetActivePlansQueryHandler : IRequestHandler<GetActivePlansQuery, IReadOnlyList<PlanDto>>
{
    private readonly IPlanReadService _planReadService;

    public GetActivePlansQueryHandler(IPlanReadService planReadService)
    {
        _planReadService = planReadService;
    }

    public Task<IReadOnlyList<PlanDto>> Handle(GetActivePlansQuery request, CancellationToken cancellationToken)
        => _planReadService.GetActive(cancellationToken);
}
