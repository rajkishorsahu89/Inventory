using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunity;

public record GetOpportunityQuery(Guid Id) : IRequest<OpportunityDto?>;
