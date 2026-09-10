using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.UpdateOpportunity;

public record UpdateOpportunityCommand(
    Guid OpportunityId,
    string Title,
    decimal EstimatedValue,
    DateOnly? ExpectedCloseDate) : IRequest;
