namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public interface IAttendanceReadService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecordDto>> GetForDate(DateOnly date, CancellationToken cancellationToken);

    Task<AttendanceRecordDto?> GetById(Guid id, CancellationToken cancellationToken);

    // Manager-scoped view — employeeIds is the caller's direct reports, not a
    // caller-supplied filter (see ILeaveRequestReadService.GetPendingForEmployees).
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployeesAndDate(IReadOnlyList<Guid> employeeIds, DateOnly date, CancellationToken cancellationToken);
}
