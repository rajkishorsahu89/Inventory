using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.UpdateMilestone;

public record UpdateMilestoneCommand(Guid ProjectId, Guid MilestoneId, string Title, DateOnly DueDate) : IRequest;
