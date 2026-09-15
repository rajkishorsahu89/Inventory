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
}
