using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Performance;
using MediatR;
using DomainPeerReview = ERP.Modules.HR.Domain.Performance.PeerReview;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public class NominateReviewerCommandHandler : IRequestHandler<NominateReviewerCommand, Guid>
{
    private readonly IPerformanceReviewRepository _reviewRepository;
    private readonly IPeerReviewRepository _peerReviewRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public NominateReviewerCommandHandler(
        IPerformanceReviewRepository reviewRepository,
        IPeerReviewRepository peerReviewRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _reviewRepository = reviewRepository;
        _peerReviewRepository = peerReviewRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(NominateReviewerCommand request, CancellationToken cancellationToken)
    {
        var review = await _reviewRepository.GetById(request.ReviewId, cancellationToken)
            ?? throw new DomainException("Review not found.");

        var peerReview = DomainPeerReview.Nominate(_tenantContext.TenantId, review.Id, request.PeerEmployeeId);
        await _peerReviewRepository.Add(peerReview, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return peerReview.Id;
    }
}
