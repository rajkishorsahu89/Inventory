using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunities;

public record GetOpportunitiesQuery : IRequest<IReadOnlyList<OpportunityDto>>;
