namespace ERP.Modules.HR.Application.Employees.Dependents;

public interface IEmployeeDependentReadService
{
    Task<IReadOnlyList<EmployeeDependentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
