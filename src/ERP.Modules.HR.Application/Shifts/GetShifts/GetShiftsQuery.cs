using MediatR;

namespace ERP.Modules.HR.Application.Shifts.GetShifts;

public record GetShiftsQuery : IRequest<IReadOnlyList<ShiftDto>>;
