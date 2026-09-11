using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record GetMyReviewsQuery : IRequest<IReadOnlyList<ReviewDto>>;
