namespace ERP.Modules.HR.Application.Departments;

public interface IDepartmentReadService
{
    Task<IReadOnlyList<DepartmentDto>> GetAll(CancellationToken cancellationToken);
}
