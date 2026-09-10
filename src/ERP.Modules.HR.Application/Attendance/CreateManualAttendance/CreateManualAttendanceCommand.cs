using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CreateManualAttendance;

public record CreateManualAttendanceCommand(
    Guid EmployeeId,
    DateOnly Date,
    DateTime CheckInAt,
    DateTime? CheckOutAt,
    AttendanceSource Source) : IRequest<Guid>;
