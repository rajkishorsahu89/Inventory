namespace ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;

public record AttendanceSessionDto(DateTime CheckInAt, DateTime? CheckOutAt);
