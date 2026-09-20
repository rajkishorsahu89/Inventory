using MediatR;

namespace ERP.Modules.HR.Application.Skills.CreateSkill;

public record CreateSkillCommand(string Name, string? Category) : IRequest<Guid>;
