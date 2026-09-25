using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;
using ERP.Modules.HR.Domain.Attendance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class AttendanceReadService : IAttendanceReadService
{
    private readonly HrDbContext _db;
    private readonly IOrganisationTimeZoneProvider _timeZoneProvider;

    public AttendanceReadService(HrDbContext db, IOrganisationTimeZoneProvider timeZoneProvider)
    {
        _db = db;
        _timeZoneProvider = timeZoneProvider;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
    {
        var rows = await ProjectRaw(_db.AttendanceRecords
                .Where(a => a.EmployeeId == employeeId)
                .OrderByDescending(a => a.Date))
            .ToListAsync(cancellationToken);
        var timeZone = await _timeZoneProvider.GetTimeZoneAsync(cancellationToken);
        return rows.Select(row => ToDto(row, timeZone)).ToList();
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForDate(DateOnly date, CancellationToken cancellationToken)
    {
        var rows = await ProjectRaw(_db.AttendanceRecords
                .Where(a => a.Date == date)
                .OrderBy(a => a.CheckInAt))
            .ToListAsync(cancellationToken);
        var timeZone = await _timeZoneProvider.GetTimeZoneAsync(cancellationToken);
        return rows.Select(row => ToDto(row, timeZone)).ToList();
    }

    public async Task<AttendanceRecordDto?> GetById(Guid id, CancellationToken cancellationToken)
    {
        var row = await ProjectRaw(_db.AttendanceRecords.Where(a => a.Id == id)).SingleOrDefaultAsync(cancellationToken);
        if (row is null)
            return null;

        var timeZone = await _timeZoneProvider.GetTimeZoneAsync(cancellationToken);
        return ToDto(row, timeZone);
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployeesAndDate(IReadOnlyList<Guid> employeeIds, DateOnly date, CancellationToken cancellationToken)
    {
        var rows = await ProjectRaw(_db.AttendanceRecords
                .Where(a => a.Date == date && employeeIds.Contains(a.EmployeeId))
                .OrderBy(a => a.CheckInAt))
            .ToListAsync(cancellationToken);
        var timeZone = await _timeZoneProvider.GetTimeZoneAsync(cancellationToken);
        return rows.Select(row => ToDto(row, timeZone)).ToList();
    }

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
    //
    // Projects to this intermediate row, not straight to AttendanceRecordDto,
    // because lateness has to be computed by comparing a TimeOnly (the shift's
    // start time) against CheckInAt — safer done in C# after materializing than
    // asking the SQL Server provider to translate that arithmetic (same
    // "anonymous-type-first" workaround as JobApplicationReadService.GetSourceSummary).
    private record RawAttendanceRow(
        Guid Id, Guid EmployeeId, string EmployeeName, DateOnly Date, DateTime CheckInAt, DateTime? CheckOutAt,
        string Source, int SessionCount, TimeOnly? ShiftStartTime, int? ShiftGraceMinutes);

    private IQueryable<RawAttendanceRow> ProjectRaw(IQueryable<AttendanceRecord> source)
        => from a in source.AsNoTracking()
           join e in _db.Employees.AsNoTracking() on a.EmployeeId equals e.Id
           join sh in _db.Shifts.AsNoTracking() on e.ShiftId equals sh.Id into shifts
           from sh in shifts.DefaultIfEmpty()
           select new RawAttendanceRow(
               a.Id, a.EmployeeId, e.FirstName + " " + e.LastName, a.Date, a.CheckInAt, a.CheckOutAt,
               a.Source.ToString(), a.Sessions.Count,
               sh != null ? sh.StartTime : (TimeOnly?)null, sh != null ? sh.GraceMinutes : (int?)null);

    // Shift.StartTime is entered and stored as plain wall-clock time in the
    // tenant's own timezone (Organisation.Timezone — see
    // IOrganisationTimeZoneProvider), while CheckInAt is a genuine UTC instant
    // (DateTime.UtcNow at self-check-in). Comparing those two directly, as this
    // used to, silently compared the wrong digits for every self-check-in outside
    // a narrow UTC-digit overlap — converting to the org's timezone here is what
    // makes both sides the same wall-clock time.
    private static AttendanceRecordDto ToDto(RawAttendanceRow row, TimeZoneInfo timeZone)
    {
        int? lateByMinutes = null;
        if (row.ShiftStartTime is not null)
        {
            var checkInLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(row.CheckInAt, DateTimeKind.Utc), timeZone);
            var actualStart = TimeOnly.FromDateTime(checkInLocal);
            var threshold = row.ShiftStartTime.Value.AddMinutes(row.ShiftGraceMinutes ?? 0);
            if (actualStart > threshold)
                lateByMinutes = (int)(actualStart - threshold).TotalMinutes;
        }

        return new AttendanceRecordDto(
            row.Id, row.EmployeeId, row.EmployeeName, row.Date, row.CheckInAt, row.CheckOutAt,
            row.Source, row.SessionCount, lateByMinutes);
    }
}
