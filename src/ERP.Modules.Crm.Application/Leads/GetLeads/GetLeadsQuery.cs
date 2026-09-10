using MediatR;

namespace ERP.Modules.Crm.Application.Leads.GetLeads;

public record GetLeadsQuery : IRequest<IReadOnlyList<LeadDto>>;
