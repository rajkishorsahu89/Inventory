namespace ERP.Modules.HR.Domain.Offboarding;

public interface IOffboardingTaskRepository
{
    Task<OffboardingTask?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(OffboardingTask task, CancellationToken cancellationToken);
    Task Remove(OffboardingTask task, CancellationToken cancellationToken);
}
