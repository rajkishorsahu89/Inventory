using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public record SubmitPeerReviewCommand(Guid PeerReviewId, int Rating, string Comments) : IRequest;
