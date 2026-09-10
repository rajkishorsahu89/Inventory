namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunities;

public interface IOpportunityReadService
{
    Task<IReadOnlyList<OpportunityDto>> GetAll(CancellationToken cancellationToken);
}
