using ERP.Modules.Crm.Application.Contacts.GetContacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.GetContact;

public record GetContactQuery(Guid Id) : IRequest<ContactDto?>;
