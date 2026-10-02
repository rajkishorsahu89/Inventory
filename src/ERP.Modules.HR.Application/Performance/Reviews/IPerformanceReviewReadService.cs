namespace ERP.Modules.HR.Application.Performance.Reviews;

public interface IPerformanceReviewReadService
{
    Task<ReviewDto?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReviewDto>> GetAll(CancellationToken cancellationToken);
}
