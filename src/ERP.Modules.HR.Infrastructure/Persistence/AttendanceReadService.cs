using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;
using ERP.Modules.HR.Domain.Attendance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class AttendanceReadService : IAttendanceReadService
{
    private readonly HrDbContext _db;

    public AttendanceReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.AttendanceRecords
                .Where(a => a.EmployeeId == employeeId)
                .OrderByDescending(a => a.Date))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForDate(DateOnly date, CancellationToken cancellationToken)
        => await Project(_db.AttendanceRecords
                .Where(a => a.Date == date)
                .OrderBy(a => a.CheckInAt))
            .ToListAsync(cancellationToken);

    public async Task<AttendanceRecordDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.AttendanceRecords.Where(a => a.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployeesAndDate(IReadOnlyList<Guid> employeeIds, DateOnly date, CancellationToken cancellationToken)
        => await Project(_db.AttendanceRecords
                .Where(a => a.Date == date && employeeIds.Contains(a.EmployeeId))
                .OrderBy(a => a.CheckInAt))
            .ToListAsync(cancellationToken);

    // Starts from the tenant-filtered AttendanceRecords set (rather than querying
    // AttendanceSession directly) so tenant scoping is inherited, not re-implemented.
    public async Task<IReadOnlyList<AttendanceSessionDto>> GetSessionsForRecord(Guid attendanceRecordId, CancellationToken cancellationToken)
        => await _db.AttendanceRecords
            .Where(a => a.Id == attendanceRecordId)
            .SelectMany(a => a.Sessions)
            .OrderBy(s => s.CheckInAt)
            .Select(s => new AttendanceSessionDto(s.CheckInAt, s.CheckOutAt))
            .ToListAsync(cancellationToken);

    public Task<int> GetPresentDaysCount(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        => _db.AttendanceRecords.Where(a => a.Date >= from && a.Date <= to).CountAsync(cancellationToken);

    // Ordering is applied by the caller before projecting, not after: EF Core
    // couldn't translate an OrderBy applied to the already-projected DTO shape
    // (it tried to reconstruct the record just to read one property back out of it).
    private IQueryable<AttendanceRecordDto> Project(IQueryable<AttendanceRecord> source)
        => source
            .AsNoTracking()
            .Join(_db.Employees.AsNoTracking(), a => a.EmployeeId, e => e.Id, (a, e) => new AttendanceRecordDto(
                a.Id,
                a.EmployeeId,
                e.FirstName + " " + e.LastName,
                a.Date,
                a.CheckInAt,
                a.CheckOutAt,
                a.Source.ToString(),
                a.Sessions.Count));
}
