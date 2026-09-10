namespace ERP.Modules.Crm.Domain.Opportunities;

public interface IOpportunityRepository
{
    Task<Opportunity?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Opportunity opportunity, CancellationToken cancellationToken);
}
