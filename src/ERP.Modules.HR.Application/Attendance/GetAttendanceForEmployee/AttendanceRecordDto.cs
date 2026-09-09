namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public record AttendanceRecordDto(
    Guid Id,
    Guid EmployeeId,
    DateOnly Date,
    DateTime CheckInAt,
    DateTime? CheckOutAt,
    string Source);
