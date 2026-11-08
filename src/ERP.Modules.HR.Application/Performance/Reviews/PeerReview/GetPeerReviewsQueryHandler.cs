using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public class GetPeerReviewsQueryHandler : IRequestHandler<GetPeerReviewsQuery, IReadOnlyList<PeerReviewDto>>
{
    private readonly IPeerReviewRepository _peerReviewRepository;
    private readonly IEmployeeReadService _employeeReadService;

    public GetPeerReviewsQueryHandler(IPeerReviewRepository peerReviewRepository, IEmployeeReadService employeeReadService)
    {
        _peerReviewRepository = peerReviewRepository;
        _employeeReadService = employeeReadService;
    }

    public async Task<IReadOnlyList<PeerReviewDto>> Handle(GetPeerReviewsQuery request, CancellationToken cancellationToken)
    {
        var peerReviews = await _peerReviewRepository.GetByReviewId(request.ReviewId, cancellationToken);

        var employeeIds = peerReviews.Select(r => r.PeerEmployeeId).Distinct().ToList();
        var employees = await Task.WhenAll(employeeIds.Select(id => _employeeReadService.GetById(id, cancellationToken)));
        var employeeNames = employees
            .Where(e => e != null)
            .ToDictionary(e => e!.Id, e => $"{e!.FirstName} {e.LastName}");

        return peerReviews
            .Select(r => new PeerReviewDto(
                r.Id,
                r.ParentReviewId,
                r.PeerEmployeeId,
                employeeNames.TryGetValue(r.PeerEmployeeId, out var name) ? name : "Unknown",
                r.Status.ToString(),
                r.Rating,
                r.Comments,
                r.NominatedAt,
                r.SubmittedAt))
            .ToList();
    }
}
