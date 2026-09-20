namespace ERP.Modules.HR.Domain.Offboarding;

public interface IExitInterviewRepository
{
    Task<ExitInterview?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
    Task Add(ExitInterview exitInterview, CancellationToken cancellationToken);
}
