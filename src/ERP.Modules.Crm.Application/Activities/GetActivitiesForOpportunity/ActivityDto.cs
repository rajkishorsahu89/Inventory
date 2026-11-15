namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;

public record ActivityDto(
    Guid Id, Guid? OpportunityId, Guid? LeadId, Guid? ContactId, string Type, string Notes, string? Subject,
    DateTime OccurredAt, DateTime CreatedAt, Guid? AuthorId);
