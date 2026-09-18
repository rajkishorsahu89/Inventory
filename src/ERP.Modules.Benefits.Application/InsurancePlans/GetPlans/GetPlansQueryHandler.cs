using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.GetPlans;

public class GetPlansQueryHandler : IRequestHandler<GetPlansQuery, IReadOnlyList<PlanDto>>
{
    private readonly IPlanReadService _planReadService;

    public GetPlansQueryHandler(IPlanReadService planReadService)
    {
        _planReadService = planReadService;
    }

    public Task<IReadOnlyList<PlanDto>> Handle(GetPlansQuery request, CancellationToken cancellationToken)
        => _planReadService.GetAll(cancellationToken);
}
