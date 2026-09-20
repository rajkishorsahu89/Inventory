using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.AssignEmployeeSkill;

public record AssignEmployeeSkillCommand(Guid EmployeeId, Guid SkillId, string Proficiency) : IRequest<Guid>;
