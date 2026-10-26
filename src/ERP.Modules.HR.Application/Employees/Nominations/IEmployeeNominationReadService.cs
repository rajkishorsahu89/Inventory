namespace ERP.Modules.HR.Application.Employees.Nominations;

public interface IEmployeeNominationReadService
{
    Task<IReadOnlyList<EmployeeNominationDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
