using ERP.Modules.PlatformAdmin.Application.Organisations;
using ERP.Platform.Subscriptions;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PlatformAdmin.Infrastructure;

public class OrganisationAdminReadService : IOrganisationAdminReadService
{
    private readonly PlatformDbContext _db;

    public OrganisationAdminReadService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<OrganisationSummaryDto>> ListOrganisations(string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Organisations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim();
            query = query.Where(o => o.Name.Contains(normalized));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrganisationSummaryDto(
                o.Id,
                o.Name,
                o.CreatedAt,
                _db.OrganisationModules.Count(m => m.OrganisationId == o.Id && m.IsActive),
                _db.OrganisationSubscriptions
                    .Where(s => s.OrganisationId == o.Id)
                    .Select(s => s.Status.ToString())
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrganisationSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<ModuleEntitlementDto>> GetEntitlements(Guid organisationId, CancellationToken cancellationToken)
        => await _db.OrganisationModules
            .AsNoTracking()
            .Where(m => m.OrganisationId == organisationId)
            .Select(m => new ModuleEntitlementDto(m.ModuleCode, m.IsActive))
            .ToListAsync(cancellationToken);

    public Task<string?> GetOrganisationName(Guid organisationId, CancellationToken cancellationToken)
        => _db.Organisations
            .AsNoTracking()
            .Where(o => o.Id == organisationId)
            .Select(o => (string?)o.Name)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PlatformStatsDto> GetPlatformStats(CancellationToken cancellationToken)
    {
        var totalOrgs = await _db.Organisations.CountAsync(cancellationToken);

        var statusCounts = await _db.OrganisationSubscriptions
            .AsNoTracking()
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int Count(SubscriptionStatus status) => statusCounts.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

        return new PlatformStatsDto(
            TotalOrgs: totalOrgs,
            TrialCount: Count(SubscriptionStatus.Trial),
            ActiveCount: Count(SubscriptionStatus.Active),
            PastDueCount: Count(SubscriptionStatus.PastDue),
            ExpiredCount: Count(SubscriptionStatus.Expired),
            CancelledCount: Count(SubscriptionStatus.Cancelled));
    }
}
