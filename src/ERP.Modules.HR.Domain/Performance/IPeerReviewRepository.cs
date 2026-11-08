namespace ERP.Modules.HR.Domain.Performance;

public interface IPeerReviewRepository
{
    Task Add(PeerReview review, CancellationToken cancellationToken);
    Task<PeerReview?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PeerReview>> GetByReviewId(Guid parentReviewId, CancellationToken cancellationToken);
}
