using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.GetAllReviews;

public class GetAllReviewsQueryHandler : IRequestHandler<GetAllReviewsQuery, IReadOnlyList<ReviewDto>>
{
    private readonly IPerformanceReviewReadService _readService;

    public GetAllReviewsQueryHandler(IPerformanceReviewReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ReviewDto>> Handle(GetAllReviewsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
