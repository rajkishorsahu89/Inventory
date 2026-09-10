using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForDate;

public record GetAttendanceForDateQuery(DateOnly Date) : IRequest<IReadOnlyList<AttendanceRecordDto>>;
