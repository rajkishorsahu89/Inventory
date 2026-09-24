using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.ReassignOpportunity;

public record ReassignOpportunityCommand(Guid OpportunityId, Guid? NewOwnerId) : IRequest;
