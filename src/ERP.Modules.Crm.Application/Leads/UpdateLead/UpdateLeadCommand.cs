using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.UpdateLead;

public record UpdateLeadCommand(
    Guid LeadId,
    string FirstName,
    string LastName,
    string Company,
    string Email,
    string? Phone,
    LeadSource Source,
    string? CampaignName = null) : IRequest;
