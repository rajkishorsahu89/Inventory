using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunity;

public class GetOpportunityQueryHandler : IRequestHandler<GetOpportunityQuery, OpportunityDto?>
{
    private readonly IOpportunityReadService _opportunityReadService;

    public GetOpportunityQueryHandler(IOpportunityReadService opportunityReadService)
    {
        _opportunityReadService = opportunityReadService;
    }

    public Task<OpportunityDto?> Handle(GetOpportunityQuery request, CancellationToken cancellationToken)
        => _opportunityReadService.GetById(request.Id, cancellationToken);
}
