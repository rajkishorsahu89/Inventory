using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceRecord;

public record GetAttendanceRecordQuery(Guid RecordId) : IRequest<AttendanceRecordDto?>;
