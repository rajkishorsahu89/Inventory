using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public record GetPeerReviewsQuery(Guid ReviewId) : IRequest<IReadOnlyList<PeerReviewDto>>;

public record PeerReviewDto(
    Guid Id,
    Guid ParentReviewId,
    Guid PeerEmployeeId,
    string PeerEmployeeName,
    string Status,
    int? Rating,
    string? Comments,
    DateTimeOffset NominatedAt,
    DateTimeOffset? SubmittedAt);
