using MediatR;

namespace ERP.Modules.HR.Application.Shifts.UpdateShift;

public record UpdateShiftCommand(Guid ShiftId, string Name, TimeOnly StartTime, TimeOnly EndTime, int GraceMinutes) : IRequest;
