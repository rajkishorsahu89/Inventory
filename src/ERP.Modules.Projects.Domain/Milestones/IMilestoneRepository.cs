namespace ERP.Modules.Projects.Domain.Milestones;

public interface IMilestoneRepository
{
    Task<Milestone?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(Milestone milestone, CancellationToken cancellationToken);
    void Remove(Milestone milestone);
}
