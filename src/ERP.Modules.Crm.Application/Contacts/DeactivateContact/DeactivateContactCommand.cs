using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.DeactivateContact;

public record DeactivateContactCommand(Guid ContactId) : IRequest;
