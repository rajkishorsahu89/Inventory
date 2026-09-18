namespace ERP.Modules.HR.Application.Offboarding;

public interface IOffboardingTaskReadService
{
    Task<IReadOnlyList<OffboardingTaskDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
}
