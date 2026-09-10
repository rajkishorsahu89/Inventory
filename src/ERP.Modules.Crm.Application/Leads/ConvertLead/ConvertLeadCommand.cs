using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ConvertLead;

public record ConvertLeadCommand(
    Guid LeadId,
    string OpportunityTitle,
    decimal EstimatedValue,
    DateOnly? ExpectedCloseDate) : IRequest<ConvertLeadResult>;

public record ConvertLeadResult(Guid ContactId, Guid OpportunityId);
