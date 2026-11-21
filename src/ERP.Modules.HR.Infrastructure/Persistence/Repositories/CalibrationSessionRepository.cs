using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class CalibrationSessionRepository : ICalibrationSessionRepository
{
    private readonly HrDbContext _db;

    public CalibrationSessionRepository(HrDbContext db) => _db = db;

    public Task<CalibrationSession?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.CalibrationSessions
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<CalibrationSession>> GetAllAsync(CancellationToken ct) =>
        await _db.CalibrationSessions
            .Include(s => s.Entries)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);

    public void Add(CalibrationSession session) => _db.CalibrationSessions.Add(session);
}
