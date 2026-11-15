namespace ERP.Modules.Crm.Domain.Activities;

// Add only — no GetById, unlike Lead/Contact/Opportunity's repositories. A
// CrmActivity is never fetched individually or mutated after creation; the only
// other access pattern (listing an opportunity's activity feed) goes through
// IActivityReadService, same "reads bypass the repository" split every other
// aggregate in this module already uses.
public interface IActivityRepository
{
    Task Add(CrmActivity activity, CancellationToken cancellationToken);
    Task<CrmActivity?> GetById(Guid id, CancellationToken cancellationToken);
}
