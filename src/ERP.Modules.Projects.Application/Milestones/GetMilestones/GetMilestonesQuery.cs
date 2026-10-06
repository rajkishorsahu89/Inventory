using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.GetMilestones;

public record GetMilestonesQuery(Guid ProjectId) : IRequest<IReadOnlyList<MilestoneDto>>;
