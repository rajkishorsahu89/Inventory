using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.PeerReview;

public class SubmitPeerReviewCommandHandler : IRequestHandler<SubmitPeerReviewCommand>
{
    private readonly IPeerReviewRepository _peerReviewRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitPeerReviewCommandHandler(IPeerReviewRepository peerReviewRepository, IUnitOfWork unitOfWork)
    {
        _peerReviewRepository = peerReviewRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SubmitPeerReviewCommand request, CancellationToken cancellationToken)
    {
        var peerReview = await _peerReviewRepository.GetById(request.PeerReviewId, cancellationToken)
            ?? throw new DomainException("Peer review not found.");

        peerReview.Submit(request.Rating, request.Comments);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
