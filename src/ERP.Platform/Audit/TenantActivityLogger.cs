using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Audit;

public class TenantActivityLogger : ITenantActivityLogger, ITenantActivityReadService
{
    private readonly PlatformDbContext _db;

    public TenantActivityLogger(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Record(Guid tenantId, Guid userId, string action, string details, CancellationToken cancellationToken)
    {
        _db.TenantActivityLog.Add(TenantActivityLog.Record(tenantId, userId, action, details));
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TenantActivityLogEntryDto>> GetRecent(
        Guid tenantId, int take, int skip, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var query = BuildQuery(tenantId, from, to, action, actorUserId);

        return await query
            .OrderByDescending(a => a.OccurredAt)
            .Skip(skip)
            .Take(take)
            .Join(_db.Users.AsNoTracking(), a => a.UserId, u => u.Id, (a, u) => new TenantActivityLogEntryDto(
                a.Id, a.Action, a.Details, u.FirstName + " " + u.LastName, u.Email, a.OccurredAt))
            .ToListAsync(cancellationToken);
    }

    public Task<int> GetCount(
        Guid tenantId, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId, CancellationToken cancellationToken)
        => BuildQuery(tenantId, from, to, action, actorUserId).CountAsync(cancellationToken);

    private IQueryable<TenantActivityLog> BuildQuery(
        Guid tenantId, DateOnly? from, DateOnly? to, string? action, Guid? actorUserId)
    {
        var query = _db.TenantActivityLog.AsNoTracking().Where(a => a.TenantId == tenantId);

        if (from is not null)
            query = query.Where(a => a.OccurredAt >= from.Value.ToDateTime(TimeOnly.MinValue));
        if (to is not null)
            query = query.Where(a => a.OccurredAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action);
        if (actorUserId is not null)
            query = query.Where(a => a.UserId == actorUserId);

        return query;
    }

    public async Task<IReadOnlyList<string>> GetDistinctActions(Guid tenantId, CancellationToken cancellationToken)
        => await _db.TenantActivityLog
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync(cancellationToken);
}
