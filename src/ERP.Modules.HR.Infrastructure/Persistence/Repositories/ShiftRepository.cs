using ERP.Modules.HR.Domain.Shifts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class ShiftRepository : IShiftRepository
{
    private readonly HrDbContext _db;

    public ShiftRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Shift?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Shifts.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken)
        => _db.Shifts.AnyAsync(s => s.TenantId == tenantId && s.Name == name && s.Id != excludeId, cancellationToken);

    public Task Add(Shift shift, CancellationToken cancellationToken)
    {
        _db.Shifts.Add(shift);
        return Task.CompletedTask;
    }

    public Task Remove(Shift shift, CancellationToken cancellationToken)
    {
        _db.Shifts.Remove(shift);
        return Task.CompletedTask;
    }
}
