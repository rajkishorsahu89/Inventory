using ERP.Modules.Crm.Application.Opportunities.GetPipelineByStage;

namespace ERP.Modules.Crm.Application.Opportunities.GetOpportunities;

public interface IOpportunityReadService
{
    Task<IReadOnlyList<OpportunityDto>> GetAll(CancellationToken cancellationToken);
    Task<OpportunityDto?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PipelineStageSummaryDto>> GetPipelineByStage(CancellationToken cancellationToken);
    Task<IReadOnlyList<OpportunityDto>> GetByContactId(Guid contactId, CancellationToken cancellationToken);
    Task<IReadOnlyList<OpportunityDto>> GetByLeadId(Guid leadId, CancellationToken cancellationToken);
}
