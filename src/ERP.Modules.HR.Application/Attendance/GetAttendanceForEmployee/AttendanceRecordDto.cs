namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public record AttendanceRecordDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    DateOnly Date,
    DateTime CheckInAt,
    DateTime? CheckOutAt,
    string Source,
    int SessionCount,
    // Null when the employee has no assigned shift, or when the check-in was at
    // or before the shift's start time plus its grace period — not just "false",
    // since "no shift assigned" and "on time" are different things a report might
    // want to tell apart.
    int? LateByMinutes);
