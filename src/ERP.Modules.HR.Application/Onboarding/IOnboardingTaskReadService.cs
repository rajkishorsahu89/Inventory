namespace ERP.Modules.HR.Application.Onboarding;

public interface IOnboardingTaskReadService
{
    Task<IReadOnlyList<OnboardingTaskDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
