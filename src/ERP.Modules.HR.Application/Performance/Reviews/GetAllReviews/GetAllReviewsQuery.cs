using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.GetAllReviews;

public record GetAllReviewsQuery : IRequest<IReadOnlyList<ReviewDto>>;
