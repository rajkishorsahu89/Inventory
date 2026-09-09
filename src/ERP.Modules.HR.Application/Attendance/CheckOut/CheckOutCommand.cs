using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckOut;

public record CheckOutCommand(Guid AttendanceRecordId) : IRequest;
