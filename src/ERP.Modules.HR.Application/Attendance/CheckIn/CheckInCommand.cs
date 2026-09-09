using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public record CheckInCommand(Guid EmployeeId, AttendanceSource Source) : IRequest<Guid>;
