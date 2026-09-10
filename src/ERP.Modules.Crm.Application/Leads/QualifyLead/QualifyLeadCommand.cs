using MediatR;

namespace ERP.Modules.Crm.Application.Leads.QualifyLead;

public record QualifyLeadCommand(Guid LeadId) : IRequest;
