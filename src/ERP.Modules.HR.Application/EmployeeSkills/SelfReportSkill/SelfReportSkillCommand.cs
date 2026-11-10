using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.SelfReportSkill;

// Skill can be from the master list (skillId) or a free-text name that gets
// found-or-created in the catalog — same tenant, lowercase match.
public record SelfReportSkillCommand(Guid EmployeeId, Guid? SkillId, string? SkillName, string Proficiency) : IRequest<Guid>;
