using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class BiometricPunchEventRepository : IBiometricPunchEventRepository
{
    private readonly HrDbContext _db;

    public BiometricPunchEventRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(BiometricPunchEvent punchEvent, CancellationToken cancellationToken)
    {
        _db.BiometricPunchEvents.Add(punchEvent);
        return Task.CompletedTask;
    }

    public Task<int> CountForDeviceToday(Guid deviceId, CancellationToken cancellationToken)
    {
        var todayStart = DateTime.UtcNow.Date;
        var tomorrowStart = todayStart.AddDays(1);

        return _db.BiometricPunchEvents.CountAsync(
            p => p.DeviceId == deviceId && p.ReceivedAt >= todayStart && p.ReceivedAt < tomorrowStart,
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountForDevicesToday(IReadOnlyList<Guid> deviceIds, CancellationToken cancellationToken)
    {
        var todayStart = DateTime.UtcNow.Date;
        var tomorrowStart = todayStart.AddDays(1);

        var counts = await _db.BiometricPunchEvents
            .Where(p => deviceIds.Contains(p.DeviceId) && p.ReceivedAt >= todayStart && p.ReceivedAt < tomorrowStart)
            .GroupBy(p => p.DeviceId)
            .Select(g => new { DeviceId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return counts.ToDictionary(c => c.DeviceId, c => c.Count);
    }

    // A DeviceUserId's historical punch rows stay Mapped=false forever even after a
    // mapping is added later — RecordDevicePunchCommandHandler resolves the mapping
    // once, at ingestion time, and never rewrites old rows — so this excludes any
    // DeviceUserId that has a CURRENT mapping, otherwise the debugging view would
    // keep "helpfully" pointing at an ID that's already been mapped.
    public async Task<IReadOnlyList<UnmappedDeviceUserIdSummary>> GetUnmappedDeviceUserIdsForDevice(
        Guid deviceId, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var groups = await _db.BiometricPunchEvents
            .Where(p => p.DeviceId == deviceId && !p.Mapped && p.ReceivedAt >= sinceUtc)
            .Where(p => !_db.EmployeeDeviceMappings.Any(m => m.DeviceId == deviceId && m.DeviceUserId == p.DeviceUserId))
            .GroupBy(p => p.DeviceUserId)
            .Select(g => new { DeviceUserId = g.Key, Count = g.Count(), LastSeenAt = g.Max(p => p.PunchAt) })
            .OrderByDescending(g => g.LastSeenAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        return groups.Select(g => new UnmappedDeviceUserIdSummary(g.DeviceUserId, g.Count, g.LastSeenAt)).ToList();
    }

    public Task<BiometricPunchEvent?> GetByDeviceAndEventId(Guid deviceId, string deviceEventId, CancellationToken cancellationToken)
        => _db.BiometricPunchEvents.SingleOrDefaultAsync(
            p => p.DeviceId == deviceId && p.DeviceEventId == deviceEventId, cancellationToken);
}
