namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public interface IAttendanceReadService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceRecordDto>> GetForDate(DateOnly date, CancellationToken cancellationToken);

    Task<AttendanceRecordDto?> GetById(Guid id, CancellationToken cancellationToken);
}
