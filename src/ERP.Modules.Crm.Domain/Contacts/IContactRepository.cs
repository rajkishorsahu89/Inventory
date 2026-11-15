namespace ERP.Modules.Crm.Domain.Contacts;

public interface IContactRepository
{
    Task<Contact?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Contact>> GetByIds(IEnumerable<Guid> ids, CancellationToken cancellationToken);
    Task Add(Contact contact, CancellationToken cancellationToken);
}
