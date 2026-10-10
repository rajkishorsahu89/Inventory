using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class ConversationProfileReadService : IConversationProfileReadService
{
    private readonly CrmDbContext _db;

    public ConversationProfileReadService(CrmDbContext db) => _db = db;

    public async Task<ConversationProfileDto?> GetAsync(Guid conversationId, CancellationToken ct)
    {
        var conv = await _db.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct);
        if (conv is null) return null;

        if (conv.LeadId.HasValue)
        {
            var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == conv.LeadId.Value, ct);
            if (lead is null) return null;

            var lastActivity = await _db.Activities
                .Where(a => a.LeadId == lead.Id)
                .OrderByDescending(a => a.OccurredAt)
                .Select(a => (DateTime?)a.OccurredAt)
                .FirstOrDefaultAsync(ct);

            return new ConversationProfileDto(
                $"{lead.FirstName} {lead.LastName}".Trim(),
                lead.Email, lead.Phone, lead.Company,
                IsLead: true,
                lead.Status.ToString(), lead.Source.ToString(),
                OpenOpportunities: 0,
                lastActivity);
        }

        if (conv.ContactId.HasValue)
        {
            var contact = await _db.Contacts.FirstOrDefaultAsync(c => c.Id == conv.ContactId.Value, ct);
            if (contact is null) return null;

            var openOpps = await _db.Opportunities
                .CountAsync(o => o.ContactId == contact.Id, ct);

            var lastActivity = await _db.Activities
                .Where(a => a.ContactId == contact.Id)
                .OrderByDescending(a => a.OccurredAt)
                .Select(a => (DateTime?)a.OccurredAt)
                .FirstOrDefaultAsync(ct);

            return new ConversationProfileDto(
                $"{contact.FirstName} {contact.LastName}".Trim(),
                contact.Email, contact.Phone, contact.CompanyName,
                IsLead: false,
                LeadStatus: null, LeadSource: null,
                openOpps, lastActivity);
        }

        return null;
    }
}
