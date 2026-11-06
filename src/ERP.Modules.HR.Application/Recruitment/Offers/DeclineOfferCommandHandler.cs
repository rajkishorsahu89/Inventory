using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class DeclineOfferCommandHandler : IRequestHandler<DeclineOfferCommand>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IOfferRepository _offerRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly INotificationBroadcaster _broadcaster;
    private readonly IUnitOfWork _unitOfWork;

    public DeclineOfferCommandHandler(
        IJobApplicationRepository applicationRepository,
        IOfferRepository offerRepository,
        ICandidateRepository candidateRepository,
        IJobPostingRepository jobPostingRepository,
        INotificationBroadcaster broadcaster,
        IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _offerRepository = offerRepository;
        _candidateRepository = candidateRepository;
        _jobPostingRepository = jobPostingRepository;
        _broadcaster = broadcaster;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeclineOfferCommand request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.JobApplicationId, cancellationToken)
            ?? throw new DomainException("Application not found.");
        if (application.CandidateId != request.CandidateId)
            throw new DomainException("This application does not belong to you.");

        var offer = await _offerRepository.GetByJobApplicationId(request.JobApplicationId, cancellationToken)
            ?? throw new DomainException("No offer found for this application.");

        offer.Decline(request.Reason);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            var candidate = await _candidateRepository.GetById(application.CandidateId, cancellationToken);
            var posting = await _jobPostingRepository.GetById(application.JobPostingId, cancellationToken);
            var candidateName = candidate is not null ? $"{candidate.FirstName} {candidate.LastName}" : "A candidate";
            var postingTitle = posting?.Title ?? "a position";
            var reasonNote = !string.IsNullOrWhiteSpace(request.Reason) ? $" Reason: {request.Reason}" : string.Empty;
            await _broadcaster.BroadcastToTenant(
                offer.TenantId,
                $"Offer declined — {candidateName}",
                $"{candidateName} declined the offer for {postingTitle}.{reasonNote}",
                "/hr/recruitment",
                NotificationCategory.Recruitment,
                cancellationToken);
        }
        catch { /* notification failure must not fail the transaction */ }
    }
}
