namespace ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;

public interface IActivityReadService
{
    Task<IReadOnlyList<ActivityDto>> GetForOpportunity(Guid opportunityId, CancellationToken cancellationToken);
}
