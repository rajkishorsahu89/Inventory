using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Skills;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class SkillTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var skill = Skill.Create(Guid.NewGuid(), "Angular", "Technical");

        Assert.Equal("Angular", skill.Name);
        Assert.Equal("Technical", skill.Category);
    }

    [Fact]
    public void Create_WithBlankName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Skill.Create(Guid.NewGuid(), " ", null));
}

public class EmployeeSkillTests
{
    [Fact]
    public void Assign_WithValidData_SetsFields()
    {
        var employeeId = Guid.NewGuid();
        var skillId = Guid.NewGuid();

        var employeeSkill = EmployeeSkill.Assign(Guid.NewGuid(), employeeId, skillId, ProficiencyLevel.Advanced);

        Assert.Equal(employeeId, employeeSkill.EmployeeId);
        Assert.Equal(skillId, employeeSkill.SkillId);
        Assert.Equal(ProficiencyLevel.Advanced, employeeSkill.Proficiency);
    }

    [Fact]
    public void UpdateProficiency_ChangesProficiency()
    {
        var employeeSkill = EmployeeSkill.Assign(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ProficiencyLevel.Beginner);

        employeeSkill.UpdateProficiency(ProficiencyLevel.Expert);

        Assert.Equal(ProficiencyLevel.Expert, employeeSkill.Proficiency);
    }
}
