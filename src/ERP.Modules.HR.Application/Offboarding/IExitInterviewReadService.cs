namespace ERP.Modules.HR.Application.Offboarding;

public interface IExitInterviewReadService
{
    Task<ExitInterviewDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken);
}
