using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Skills;

// An employee's assessed proficiency in a catalog Skill — assigned by a manager
// or HR (not self-reported), unlike Certification which an employee adds for
// themselves. One row per employee+skill; re-assigning updates the same row's
// proficiency rather than layering duplicate rows.
public class EmployeeSkill : Entity
{
    public Guid EmployeeId { get; private set; }
    public Guid SkillId { get; private set; }
    public ProficiencyLevel Proficiency { get; private set; }
    public DateOnly AssignedOn { get; private set; }

    private EmployeeSkill()
    {
        // EF Core
    }

    public static EmployeeSkill Assign(Guid tenantId, Guid employeeId, Guid skillId, ProficiencyLevel proficiency)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            SkillId = skillId,
            Proficiency = proficiency,
            AssignedOn = DateOnly.FromDateTime(DateTimeOffset.UtcNow.Date)
        };

    public void UpdateProficiency(ProficiencyLevel proficiency)
    {
        Proficiency = proficiency;
    }
}
