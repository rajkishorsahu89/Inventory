using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetMyDirectReports;

public class GetMyDirectReportsQueryHandler : IRequestHandler<GetMyDirectReportsQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMyDirectReportsQueryHandler(IEmployeeReadService employeeReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<EmployeeDto>> Handle(GetMyDirectReportsQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        return await _employeeReadService.GetByManagerId(me.Id, cancellationToken);
    }
}
