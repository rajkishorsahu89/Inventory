using MediatR;

namespace ERP.Modules.HR.Application.Shifts.GetShifts;

public class GetShiftsQueryHandler : IRequestHandler<GetShiftsQuery, IReadOnlyList<ShiftDto>>
{
    private readonly IShiftReadService _shiftReadService;

    public GetShiftsQueryHandler(IShiftReadService shiftReadService)
    {
        _shiftReadService = shiftReadService;
    }

    public Task<IReadOnlyList<ShiftDto>> Handle(GetShiftsQuery request, CancellationToken cancellationToken)
        => _shiftReadService.GetAll(cancellationToken);
}
