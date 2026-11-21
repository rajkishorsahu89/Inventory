using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.CreateLead;

public record CreateLeadCommand(
    string FirstName,
    string LastName,
    string Company,
    string Email,
    string? Phone,
    LeadSource Source,
    string? CampaignName = null) : IRequest<Guid>;
