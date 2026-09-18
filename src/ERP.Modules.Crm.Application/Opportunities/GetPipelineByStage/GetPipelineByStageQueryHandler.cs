using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetPipelineByStage;

public class GetPipelineByStageQueryHandler : IRequestHandler<GetPipelineByStageQuery, IReadOnlyList<PipelineStageSummaryDto>>
{
    private readonly IOpportunityReadService _opportunityReadService;

    public GetPipelineByStageQueryHandler(IOpportunityReadService opportunityReadService)
    {
        _opportunityReadService = opportunityReadService;
    }

    public Task<IReadOnlyList<PipelineStageSummaryDto>> Handle(GetPipelineByStageQuery request, CancellationToken cancellationToken)
        => _opportunityReadService.GetPipelineByStage(cancellationToken);
}
