using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunitiesForLead;

public record GetOpportunitiesForLeadQuery(Guid LeadId) : IRequest<IReadOnlyList<OpportunityDto>>;

public class GetOpportunitiesForLeadQueryHandler : IRequestHandler<GetOpportunitiesForLeadQuery, IReadOnlyList<OpportunityDto>>
{
    private readonly IOpportunityReadService _service;

    public GetOpportunitiesForLeadQueryHandler(IOpportunityReadService service) => _service = service;

    public Task<IReadOnlyList<OpportunityDto>> Handle(GetOpportunitiesForLeadQuery request, CancellationToken ct)
        => _service.GetByLeadId(request.LeadId, ct);
}
