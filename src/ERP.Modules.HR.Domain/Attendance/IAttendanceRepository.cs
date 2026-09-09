namespace ERP.Modules.HR.Domain.Attendance;

public interface IAttendanceRepository
{
    Task<AttendanceRecord?> GetByEmployeeAndDate(Guid employeeId, DateOnly date, CancellationToken cancellationToken);
    Task<AttendanceRecord?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(AttendanceRecord record, CancellationToken cancellationToken);
}
