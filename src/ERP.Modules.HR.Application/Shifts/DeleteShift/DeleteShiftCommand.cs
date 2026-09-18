using MediatR;

namespace ERP.Modules.HR.Application.Shifts.DeleteShift;

public record DeleteShiftCommand(Guid ShiftId) : IRequest;
