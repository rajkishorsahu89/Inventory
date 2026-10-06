namespace ERP.Modules.Projects.Application.Milestones.GetMilestones;

public interface IMilestoneReadService
{
    Task<IReadOnlyList<MilestoneDto>> GetByProject(Guid projectId, CancellationToken cancellationToken);
}
