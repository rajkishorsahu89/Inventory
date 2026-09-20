using ERP.BuildingBlocks.Identity;
using MediatR;

namespace ERP.Modules.Payroll.Application.SalaryRevisions.GetMySalaryRevisionRequests;

// "Mine" here means "requested by me" (RequestedByUserId), the manager side of the
// workflow — not "about me" as an employee, which GetSalaryRevisionsForEmployee
// covers instead.
public class GetMySalaryRevisionRequestsQueryHandler : IRequestHandler<GetMySalaryRevisionRequestsQuery, IReadOnlyList<SalaryRevisionRequestDto>>
{
    private readonly ISalaryRevisionRequestReadService _readService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMySalaryRevisionRequestsQueryHandler(ISalaryRevisionRequestReadService readService, ICurrentUserContext currentUserContext)
    {
        _readService = readService;
        _currentUserContext = currentUserContext;
    }

    public Task<IReadOnlyList<SalaryRevisionRequestDto>> Handle(GetMySalaryRevisionRequestsQuery request, CancellationToken cancellationToken)
        => _readService.GetRequestedByUser(_currentUserContext.UserId, cancellationToken);
}
