using MediatR;

namespace ERP.Modules.HR.Application.Skills.GetSkills;

public record GetSkillsQuery : IRequest<IReadOnlyList<SkillDto>>;
