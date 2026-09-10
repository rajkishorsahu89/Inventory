using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.CreateOpportunity;

public record CreateOpportunityCommand(
    Guid ContactId,
    string Title,
    decimal EstimatedValue,
    DateOnly? ExpectedCloseDate) : IRequest<Guid>;
