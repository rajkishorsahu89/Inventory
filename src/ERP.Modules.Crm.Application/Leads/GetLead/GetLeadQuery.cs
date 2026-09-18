using ERP.Modules.Crm.Application.Leads.GetLeads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.GetLead;

public record GetLeadQuery(Guid Id) : IRequest<LeadDto?>;
