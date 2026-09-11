using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record GetTeamReviewsQuery : IRequest<IReadOnlyList<ReviewDto>>;
