using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.DeleteMilestone;

public record DeleteMilestoneCommand(Guid ProjectId, Guid MilestoneId) : IRequest;
