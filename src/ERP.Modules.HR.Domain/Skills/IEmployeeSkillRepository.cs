namespace ERP.Modules.HR.Domain.Skills;

public interface IEmployeeSkillRepository
{
    Task<EmployeeSkill?> GetById(Guid id, CancellationToken cancellationToken);
    Task<EmployeeSkill?> GetByEmployeeAndSkill(Guid employeeId, Guid skillId, CancellationToken cancellationToken);

    // Referenced by DeleteSkillCommandHandler — a skill currently assigned to an
    // employee can't be deleted out from under them, same reasoning
    // IEmployeeRepository.AnyWithDepartmentId already applies to Department.
    Task<bool> AnyForSkill(Guid skillId, CancellationToken cancellationToken);
    Task Add(EmployeeSkill employeeSkill, CancellationToken cancellationToken);
    Task Remove(EmployeeSkill employeeSkill, CancellationToken cancellationToken);
}
