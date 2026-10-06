using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.CreateMilestone;

public record CreateMilestoneCommand(Guid ProjectId, string Title, DateOnly DueDate) : IRequest<Guid>;
