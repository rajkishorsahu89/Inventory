using ERP.BuildingBlocks.Identity;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetMyGrievances;

public class GetMyGrievancesQueryHandler : IRequestHandler<GetMyGrievancesQuery, IReadOnlyList<EmployeeCaseDto>>
{
    private readonly IEmployeeCaseReadService _readService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMyGrievancesQueryHandler(IEmployeeCaseReadService readService, ICurrentUserContext currentUserContext)
    {
        _readService = readService;
        _currentUserContext = currentUserContext;
    }

    public Task<IReadOnlyList<EmployeeCaseDto>> Handle(GetMyGrievancesQuery request, CancellationToken cancellationToken)
        => _readService.GetGrievancesRaisedBy(request.EmployeeId, _currentUserContext.UserId, cancellationToken);
}
