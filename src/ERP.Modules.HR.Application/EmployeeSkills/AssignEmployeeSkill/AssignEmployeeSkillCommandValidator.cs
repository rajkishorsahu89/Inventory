using ERP.Modules.HR.Domain.Skills;
using FluentValidation;

namespace ERP.Modules.HR.Application.EmployeeSkills.AssignEmployeeSkill;

public class AssignEmployeeSkillCommandValidator : AbstractValidator<AssignEmployeeSkillCommand>
{
    public AssignEmployeeSkillCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.SkillId).NotEmpty();
        RuleFor(x => x.Proficiency).IsEnumName(typeof(ProficiencyLevel), caseSensitive: false);
    }
}
