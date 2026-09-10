namespace ERP.Modules.Crm.Application.Contacts.GetContacts;

public interface IContactReadService
{
    Task<IReadOnlyList<ContactDto>> GetAll(CancellationToken cancellationToken);
}
