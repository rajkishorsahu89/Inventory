using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.AdvanceOpportunityStage;

public record AdvanceOpportunityStageCommand(Guid OpportunityId) : IRequest;
