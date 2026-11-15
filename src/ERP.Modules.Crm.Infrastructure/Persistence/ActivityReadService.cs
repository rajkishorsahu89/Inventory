using ERP.Modules.Crm.Application.Activities.GetActivitiesForOpportunity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class ActivityReadService : IActivityReadService
{
    private readonly CrmDbContext _db;

    public ActivityReadService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ActivityDto>> GetForOpportunity(Guid opportunityId, CancellationToken cancellationToken)
        => await _db.Activities
            .AsNoTracking()
            .Where(a => a.OpportunityId == opportunityId)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new ActivityDto(a.Id, a.OpportunityId, a.LeadId, a.ContactId, a.Type.ToString(), a.Notes, a.Subject, a.OccurredAt, a.CreatedAt, a.AuthorId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ActivityDto>> GetForLead(Guid leadId, CancellationToken cancellationToken)
        => await _db.Activities
            .AsNoTracking()
            .Where(a => a.LeadId == leadId)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new ActivityDto(a.Id, a.OpportunityId, a.LeadId, a.ContactId, a.Type.ToString(), a.Notes, a.Subject, a.OccurredAt, a.CreatedAt, a.AuthorId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ActivityDto>> GetForContact(Guid contactId, CancellationToken cancellationToken)
        => await _db.Activities
            .AsNoTracking()
            .Where(a => a.ContactId == contactId)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new ActivityDto(a.Id, a.OpportunityId, a.LeadId, a.ContactId, a.Type.ToString(), a.Notes, a.Subject, a.OccurredAt, a.CreatedAt, a.AuthorId))
            .ToListAsync(cancellationToken);
}
