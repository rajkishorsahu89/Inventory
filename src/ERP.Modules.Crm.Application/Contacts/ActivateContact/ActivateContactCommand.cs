using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.ActivateContact;

public record ActivateContactCommand(Guid ContactId) : IRequest;
