using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;

public record GetAttendanceSessionsForRecordQuery(Guid AttendanceRecordId) : IRequest<IReadOnlyList<AttendanceSessionDto>>;
