namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunities;

public record OpportunityDto(
    Guid Id,
    Guid ContactId,
    string Title,
    decimal EstimatedValue,
    string Stage,
    DateOnly? ExpectedCloseDate,
    DateTime CreatedAt,
    Guid? OwnerId);
