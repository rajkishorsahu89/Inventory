using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.MarkOpportunityWon;

public record MarkOpportunityWonCommand(Guid OpportunityId) : IRequest;
