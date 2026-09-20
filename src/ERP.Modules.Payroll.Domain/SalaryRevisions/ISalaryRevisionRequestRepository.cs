namespace ERP.Modules.Payroll.Domain.SalaryRevisions;

public interface ISalaryRevisionRequestRepository
{
    Task<SalaryRevisionRequest?> GetById(Guid id, CancellationToken cancellationToken);
    Task Add(SalaryRevisionRequest request, CancellationToken cancellationToken);
}
