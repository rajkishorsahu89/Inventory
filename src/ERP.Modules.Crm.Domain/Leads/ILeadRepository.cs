namespace ERP.Modules.Crm.Domain.Leads;

public interface ILeadRepository
{
    Task<Lead?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Lead lead, CancellationToken cancellationToken);
}
