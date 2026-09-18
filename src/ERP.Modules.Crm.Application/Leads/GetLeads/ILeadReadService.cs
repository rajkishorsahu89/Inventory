namespace ERP.Modules.Crm.Application.Leads.GetLeads;

public interface ILeadReadService
{
    Task<IReadOnlyList<LeadDto>> GetAll(CancellationToken cancellationToken);
    Task<LeadDto?> GetById(Guid id, CancellationToken cancellationToken);
}
