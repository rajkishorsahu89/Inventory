using ERP.Modules.PlatformAdmin.Application.Organisations;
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
                _db.OrganisationModules.Count(m => m.OrganisationId == o.Id && m.IsActive)))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrganisationSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<ModuleEntitlementDto>> GetEntitlements(Guid organisationId, CancellationToken cancellationToken)
        => await _db.OrganisationModules
            .AsNoTracking()
            .Where(m => m.OrganisationId == organisationId)
            .Select(m => new ModuleEntitlementDto(m.ModuleCode, m.IsActive))
            .ToListAsync(cancellationToken);
}
