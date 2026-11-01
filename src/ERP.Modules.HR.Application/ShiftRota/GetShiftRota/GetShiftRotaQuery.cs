using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.GetShiftRota;

public record GetShiftRotaQuery(DateOnly From, DateOnly To) : IRequest<IReadOnlyList<ShiftRotaEntryDto>>;
