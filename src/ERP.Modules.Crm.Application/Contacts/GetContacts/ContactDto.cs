namespace ERP.Modules.Crm.Application.Contacts.GetContacts;

public record ContactDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string CompanyName,
    Guid? LeadId,
    DateTime CreatedAt,
    bool IsActive,
    DateTime? FollowUpAt);
