using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.GetReview;

public record GetReviewQuery(Guid Id) : IRequest<ReviewDto?>;
