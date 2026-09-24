using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ReassignLead;

// NewOwnerId null unassigns the lead rather than requiring a target — same
// shape as Lead.OwnerId itself.
public record ReassignLeadCommand(Guid LeadId, Guid? NewOwnerId) : IRequest;
