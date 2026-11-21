using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.RequestShiftSwap;

public record RequestShiftSwapCommand(
    Guid RequestingEmployeeId,
    Guid TargetEmployeeId,
    DateOnly RequestingDate,
    DateOnly TargetDate,
    string? Note) : IRequest<Guid>;
