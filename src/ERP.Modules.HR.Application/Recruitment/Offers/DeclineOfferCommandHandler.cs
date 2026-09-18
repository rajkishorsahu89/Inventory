using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class DeclineOfferCommandHandler : IRequestHandler<DeclineOfferCommand>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IOfferRepository _offerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeclineOfferCommandHandler(IJobApplicationRepository applicationRepository, IOfferRepository offerRepository, IUnitOfWork unitOfWork)
    {
        _applicationRepository = applicationRepository;
        _offerRepository = offerRepository;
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
    }
}
