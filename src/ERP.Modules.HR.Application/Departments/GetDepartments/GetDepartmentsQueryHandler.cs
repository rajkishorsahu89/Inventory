using MediatR;

namespace ERP.Modules.HR.Application.Departments.GetDepartments;

public class GetDepartmentsQueryHandler : IRequestHandler<GetDepartmentsQuery, IReadOnlyList<DepartmentDto>>
{
    private readonly IDepartmentReadService _departmentReadService;

    public GetDepartmentsQueryHandler(IDepartmentReadService departmentReadService)
    {
        _departmentReadService = departmentReadService;
    }

    public Task<IReadOnlyList<DepartmentDto>> Handle(GetDepartmentsQuery request, CancellationToken cancellationToken)
        => _departmentReadService.GetAll(cancellationToken);
}
