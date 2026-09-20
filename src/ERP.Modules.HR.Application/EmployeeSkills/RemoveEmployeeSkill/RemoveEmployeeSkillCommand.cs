using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.RemoveEmployeeSkill;

public record RemoveEmployeeSkillCommand(Guid EmployeeSkillId) : IRequest;
