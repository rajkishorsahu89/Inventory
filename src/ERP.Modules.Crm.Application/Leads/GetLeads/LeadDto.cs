namespace ERP.Modules.Crm.Application.Leads.GetLeads;

public record LeadDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Company,
    string Email,
    string? Phone,
    string Source,
    string Status,
    DateTime CreatedAt,
    Guid? OwnerId,
    DateTime? FollowUpAt,
    string? CampaignName);
