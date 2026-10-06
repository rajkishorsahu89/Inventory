using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.CompleteMilestone;

public record CompleteMilestoneCommand(Guid ProjectId, Guid MilestoneId) : IRequest;
