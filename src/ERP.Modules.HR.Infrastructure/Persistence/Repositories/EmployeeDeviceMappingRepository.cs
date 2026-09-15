using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeDeviceMappingRepository : IEmployeeDeviceMappingRepository
{
    private readonly HrDbContext _db;

    public EmployeeDeviceMappingRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<EmployeeDeviceMapping?> GetByDeviceAndDeviceUserId(Guid deviceId, string deviceUserId, CancellationToken cancellationToken)
        => _db.EmployeeDeviceMappings.SingleOrDefaultAsync(m => m.DeviceId == deviceId && m.DeviceUserId == deviceUserId, cancellationToken);

    public async Task<IReadOnlyList<EmployeeDeviceMapping>> GetAllForDevice(Guid deviceId, CancellationToken cancellationToken)
        => await _db.EmployeeDeviceMappings.Where(m => m.DeviceId == deviceId).ToListAsync(cancellationToken);

    public Task<EmployeeDeviceMapping?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.EmployeeDeviceMappings.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task Add(EmployeeDeviceMapping mapping, CancellationToken cancellationToken)
    {
        _db.EmployeeDeviceMappings.Add(mapping);
        return Task.CompletedTask;
    }

    public Task Remove(EmployeeDeviceMapping mapping, CancellationToken cancellationToken)
    {
        _db.EmployeeDeviceMappings.Remove(mapping);
        return Task.CompletedTask;
    }
}
