using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.GetReview;

public class GetReviewQueryHandler : IRequestHandler<GetReviewQuery, ReviewDto?>
{
    private readonly IPerformanceReviewReadService _readService;

    public GetReviewQueryHandler(IPerformanceReviewReadService readService)
    {
        _readService = readService;
    }

    public Task<ReviewDto?> Handle(GetReviewQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
