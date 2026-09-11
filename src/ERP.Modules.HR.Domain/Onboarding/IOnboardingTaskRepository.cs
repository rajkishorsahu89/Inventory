namespace ERP.Modules.HR.Domain.Onboarding;

public interface IOnboardingTaskRepository
{
    Task<OnboardingTask?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(OnboardingTask task, CancellationToken cancellationToken);
    Task Remove(OnboardingTask task, CancellationToken cancellationToken);
}
