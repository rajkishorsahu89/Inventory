using MediatR;

namespace ERP.Modules.HR.Application.Employees.AssignEmployeeShift;

public record AssignEmployeeShiftCommand(Guid EmployeeId, Guid? ShiftId) : IRequest;
