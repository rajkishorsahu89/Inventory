namespace ERP.Modules.Crm.Domain.Contacts;

public interface IContactRepository
{
    Task<Contact?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Contact contact, CancellationToken cancellationToken);
}
