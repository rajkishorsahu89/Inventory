using ERP.BuildingBlocks.Identity;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.GetMyProfile;

public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, EmployeeDto?>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetMyProfileQueryHandler(IEmployeeReadService employeeReadService, ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _currentUserContext = currentUserContext;
    }

    public Task<EmployeeDto?> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
        => _employeeReadService.GetByUserId(_currentUserContext.UserId, cancellationToken);
}
