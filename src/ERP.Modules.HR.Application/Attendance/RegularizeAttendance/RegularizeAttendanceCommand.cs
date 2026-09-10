using MediatR;

namespace ERP.Modules.HR.Application.Attendance.RegularizeAttendance;

public record RegularizeAttendanceCommand(Guid AttendanceRecordId, DateTime CheckInAt, DateTime? CheckOutAt) : IRequest;
