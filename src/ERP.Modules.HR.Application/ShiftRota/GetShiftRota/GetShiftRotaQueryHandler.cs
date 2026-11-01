using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.GetShiftRota;

public class GetShiftRotaQueryHandler : IRequestHandler<GetShiftRotaQuery, IReadOnlyList<ShiftRotaEntryDto>>
{
    private readonly IShiftRotaReadService _readService;

    public GetShiftRotaQueryHandler(IShiftRotaReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ShiftRotaEntryDto>> Handle(GetShiftRotaQuery request, CancellationToken cancellationToken)
        => _readService.GetByDateRange(request.From, request.To, cancellationToken);
}
