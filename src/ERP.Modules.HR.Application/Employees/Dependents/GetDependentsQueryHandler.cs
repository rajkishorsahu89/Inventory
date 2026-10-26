using MediatR;

namespace ERP.Modules.HR.Application.Employees.Dependents;

public class GetDependentsQueryHandler : IRequestHandler<GetDependentsQuery, IReadOnlyList<EmployeeDependentDto>>
{
    private readonly IEmployeeDependentReadService _readService;

    public GetDependentsQueryHandler(IEmployeeDependentReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeDependentDto>> Handle(GetDependentsQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
