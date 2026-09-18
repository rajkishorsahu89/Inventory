using ERP.Modules.HR.Application.Shifts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class ShiftReadService : IShiftReadService
{
    private readonly HrDbContext _db;

    public ShiftReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ShiftDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Shifts
            .AsNoTracking()
            .OrderBy(s => s.StartTime)
            .Select(s => new ShiftDto(s.Id, s.Name, s.StartTime, s.EndTime, s.GraceMinutes))
            .ToListAsync(cancellationToken);
}
