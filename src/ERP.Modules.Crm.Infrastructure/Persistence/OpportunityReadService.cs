using ERP.Modules.Crm.Application.Opportunities.GetOpportunities;
using ERP.Modules.Crm.Application.Opportunities.GetPipelineByStage;
using ERP.Modules.Crm.Domain.Opportunities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class OpportunityReadService : IOpportunityReadService
{
    private static readonly OpportunityStage[] OpenStages =
    [
        OpportunityStage.Qualification, OpportunityStage.Proposal, OpportunityStage.Negotiation
    ];

    private readonly CrmDbContext _db;

    public OpportunityReadService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OpportunityDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Opportunities
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OpportunityDto(
                o.Id, o.ContactId, o.Title, o.EstimatedValue, o.Stage.ToString(), o.ExpectedCloseDate, o.CreatedAt, o.OwnerId))
            .ToListAsync(cancellationToken);

    public Task<OpportunityDto?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Opportunities
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OpportunityDto(
                o.Id, o.ContactId, o.Title, o.EstimatedValue, o.Stage.ToString(), o.ExpectedCloseDate, o.CreatedAt, o.OwnerId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<OpportunityDto>> GetByContactId(Guid contactId, CancellationToken cancellationToken)
        => await _db.Opportunities
            .AsNoTracking()
            .Where(o => o.ContactId == contactId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OpportunityDto(
                o.Id, o.ContactId, o.Title, o.EstimatedValue, o.Stage.ToString(), o.ExpectedCloseDate, o.CreatedAt, o.OwnerId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpportunityDto>> GetByLeadId(Guid leadId, CancellationToken cancellationToken)
    {
        var contactId = await _db.Contacts
            .Where(c => c.LeadId == leadId)
            .Select(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (contactId == Guid.Empty) return [];
        return await GetByContactId(contactId, cancellationToken);
    }

    // Grouped into an anonymous type first, then mapped to the DTO — EF Core can't
    // translate GroupBy directly into a record constructor in the same Select
    // (same fix as JobApplicationReadService.GetSourceSummary in the HR module).
    public async Task<IReadOnlyList<PipelineStageSummaryDto>> GetPipelineByStage(CancellationToken cancellationToken)
    {
        var rows = await _db.Opportunities
            .AsNoTracking()
            .Where(o => OpenStages.Contains(o.Stage))
            .GroupBy(o => o.Stage)
            .Select(g => new { Stage = g.Key, Count = g.Count(), TotalValue = g.Sum(o => o.EstimatedValue) })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new PipelineStageSummaryDto(r.Stage.ToString(), r.Count, r.TotalValue)).ToList();
    }
}
