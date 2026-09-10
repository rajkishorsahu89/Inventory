using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.MarkOpportunityLost;

public record MarkOpportunityLostCommand(Guid OpportunityId) : IRequest;
