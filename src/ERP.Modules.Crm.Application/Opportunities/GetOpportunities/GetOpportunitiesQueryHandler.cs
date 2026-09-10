using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunities;

public class GetOpportunitiesQueryHandler : IRequestHandler<GetOpportunitiesQuery, IReadOnlyList<OpportunityDto>>
{
    private readonly IOpportunityReadService _opportunityReadService;

    public GetOpportunitiesQueryHandler(IOpportunityReadService opportunityReadService)
    {
        _opportunityReadService = opportunityReadService;
    }

    public Task<IReadOnlyList<OpportunityDto>> Handle(GetOpportunitiesQuery request, CancellationToken cancellationToken)
        => _opportunityReadService.GetAll(cancellationToken);
}
