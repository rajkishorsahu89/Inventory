using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GetBonusesForEmployee;

public class GetBonusesForEmployeeQueryHandler : IRequestHandler<GetBonusesForEmployeeQuery, IReadOnlyList<BonusDto>>
{
    private readonly IBonusReadService _readService;

    public GetBonusesForEmployeeQueryHandler(IBonusReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<BonusDto>> Handle(GetBonusesForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
