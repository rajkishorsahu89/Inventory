using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public record NominateReviewerCommand(Guid ReviewId, Guid PeerEmployeeId) : IRequest<Guid>;
