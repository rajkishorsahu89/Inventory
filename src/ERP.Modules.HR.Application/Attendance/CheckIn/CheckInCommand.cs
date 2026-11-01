using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public record CheckInCommand(
    Guid EmployeeId,
    AttendanceSource Source,
    double? Latitude = null,
    double? Longitude = null) : IRequest<Guid>;
