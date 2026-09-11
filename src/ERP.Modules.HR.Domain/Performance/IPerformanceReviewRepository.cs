namespace ERP.Modules.HR.Domain.Performance;

public interface IPerformanceReviewRepository
{
    Task Add(PerformanceReview review, CancellationToken cancellationToken);

    Task<PerformanceReview?> GetById(Guid id, CancellationToken cancellationToken);
}
