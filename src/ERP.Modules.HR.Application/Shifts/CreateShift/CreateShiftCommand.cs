using MediatR;

namespace ERP.Modules.HR.Application.Shifts.CreateShift;

public record CreateShiftCommand(string Name, TimeOnly StartTime, TimeOnly EndTime, int GraceMinutes) : IRequest<Guid>;
