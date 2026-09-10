using MediatR;

namespace ERP.Modules.Crm.Application.Leads.DisqualifyLead;

public record DisqualifyLeadCommand(Guid LeadId) : IRequest;
