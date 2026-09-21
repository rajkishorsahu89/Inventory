namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;

public interface IActivityReadService
{
    Task<IReadOnlyList<ActivityDto>> GetForOpportunity(Guid opportunityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ActivityDto>> GetForLead(Guid leadId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ActivityDto>> GetForContact(Guid contactId, CancellationToken cancellationToken);
}
