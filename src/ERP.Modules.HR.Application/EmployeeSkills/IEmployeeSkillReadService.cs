namespace ERP.Modules.HR.Application.EmployeeSkills;

public interface IEmployeeSkillReadService
{
    Task<IReadOnlyList<EmployeeSkillDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
