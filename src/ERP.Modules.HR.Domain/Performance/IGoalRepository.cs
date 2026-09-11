namespace ERP.Modules.HR.Domain.Performance;

public interface IGoalRepository
{
    Task Add(Goal goal, CancellationToken cancellationToken);

    Task<Goal?> GetById(Guid id, CancellationToken cancellationToken);
}
