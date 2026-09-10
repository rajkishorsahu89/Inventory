using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.UpdateContact;

public record UpdateContactCommand(
    Guid ContactId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string CompanyName) : IRequest;
