using MediatR;

namespace ERP.Modules.HR.Application.Skills.DeleteSkill;

public record DeleteSkillCommand(Guid SkillId) : IRequest;
