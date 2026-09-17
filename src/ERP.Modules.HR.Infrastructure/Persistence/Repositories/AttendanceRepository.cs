using ERP.Modules.HR.Domain.Attendance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly HrDbContext _db;

    public AttendanceRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<AttendanceRecord?> GetByEmployeeAndDate(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
        => _db.AttendanceRecords.Include(a => a.Sessions).SingleOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == date, cancellationToken);

    public Task<AttendanceRecord?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.AttendanceRecords.Include(a => a.Sessions).SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task Add(AttendanceRecord record, CancellationToken cancellationToken)
    {
        _db.AttendanceRecords.Add(record);
        return Task.CompletedTask;
    }
}
