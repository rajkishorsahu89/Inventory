using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.CreateContact;

public record CreateContactCommand(
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string CompanyName) : IRequest<Guid>;
