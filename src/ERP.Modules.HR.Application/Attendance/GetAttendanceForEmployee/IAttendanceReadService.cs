using ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public interface IAttendanceReadService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecordDto>> GetForDate(DateOnly date, CancellationToken cancellationToken);

    Task<AttendanceRecordDto?> GetById(Guid id, CancellationToken cancellationToken);

    // Manager-scoped view — employeeIds is the caller's direct reports, not a
    // caller-supplied filter (see ILeaveRequestReadService.GetPendingForEmployees).
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployeesAndDate(IReadOnlyList<Guid> employeeIds, DateOnly date, CancellationToken cancellationToken);

    // Detail-on-demand for the admin table's session breakdown — not folded into
    // the flat AttendanceRecordDto above, which only carries a SessionCount.
    Task<IReadOnlyList<AttendanceSessionDto>> GetSessionsForRecord(Guid attendanceRecordId, CancellationToken cancellationToken);

    // A plain count, not a hydrated list — GetAttendanceSummaryQueryHandler only
    // needs the number of employee-days present in the range (one AttendanceRecord
    // per employee per date, by construction), so there's no reason to materialize
    // every record for what could be a whole month across the whole org.
    Task<int> GetPresentDaysCount(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}
