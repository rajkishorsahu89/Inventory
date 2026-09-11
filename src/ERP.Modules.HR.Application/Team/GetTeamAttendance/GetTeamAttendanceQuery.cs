using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetTeamAttendance;

public record GetTeamAttendanceQuery(DateOnly Date) : IRequest<IReadOnlyList<AttendanceRecordDto>>;
