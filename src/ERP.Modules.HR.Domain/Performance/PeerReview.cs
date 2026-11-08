using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Performance;

public class PeerReview : Entity
{
    public Guid ParentReviewId { get; private set; }
    public Guid PeerEmployeeId { get; private set; }
    public PeerReviewStatus Status { get; private set; }
    public int? Rating { get; private set; }
    public string? Comments { get; private set; }
    public DateTimeOffset NominatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    private PeerReview() { }

    public static PeerReview Nominate(Guid tenantId, Guid parentReviewId, Guid peerEmployeeId)
    {
        return new PeerReview
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ParentReviewId = parentReviewId,
            PeerEmployeeId = peerEmployeeId,
            Status = PeerReviewStatus.Pending,
            NominatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Submit(int rating, string comments)
    {
        if (Status != PeerReviewStatus.Pending)
            throw new DomainException("Only a pending peer review can be submitted.");
        if (rating is < 1 or > 5)
            throw new DomainException("Rating must be between 1 and 5.");
        if (string.IsNullOrWhiteSpace(comments))
            throw new DomainException("Comments are required to submit a peer review.");

        Rating = rating;
        Comments = comments.Trim();
        Status = PeerReviewStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
    }
}
