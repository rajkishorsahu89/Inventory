namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public interface IAttendanceReadService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
