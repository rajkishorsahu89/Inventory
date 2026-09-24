namespace ERP.Modules.Payroll.Application.SalaryRevisions;

public interface ISalaryRevisionRequestReadService
{
    Task<SalaryRevisionRequestDto?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<SalaryRevisionRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SalaryRevisionRequestDto>> GetPending(CancellationToken cancellationToken);
    Task<IReadOnlyList<SalaryRevisionRequestDto>> GetRequestedByUser(Guid userId, CancellationToken cancellationToken);
}
