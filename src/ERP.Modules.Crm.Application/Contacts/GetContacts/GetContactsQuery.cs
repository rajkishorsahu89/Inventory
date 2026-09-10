using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.GetContacts;

public record GetContactsQuery : IRequest<IReadOnlyList<ContactDto>>;
