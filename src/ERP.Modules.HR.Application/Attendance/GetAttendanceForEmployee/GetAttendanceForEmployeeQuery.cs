using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public record GetAttendanceForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<AttendanceRecordDto>>;
