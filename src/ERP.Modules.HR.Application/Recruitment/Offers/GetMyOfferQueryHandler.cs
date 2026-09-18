using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

// Returns null both when there's no offer and when the application isn't the
// caller's own — same "don't confirm existence to a non-owner" shape as
// UserService.RequestPasswordReset being silent on an unknown email.
public class GetMyOfferQueryHandler : IRequestHandler<GetMyOfferQuery, OfferDto?>
{
    private readonly IJobApplicationRepository _applicationRepository;
    private readonly IOfferReadService _offerReadService;

    public GetMyOfferQueryHandler(IJobApplicationRepository applicationRepository, IOfferReadService offerReadService)
    {
        _applicationRepository = applicationRepository;
        _offerReadService = offerReadService;
    }

    public async Task<OfferDto?> Handle(GetMyOfferQuery request, CancellationToken cancellationToken)
    {
        var application = await _applicationRepository.GetById(request.JobApplicationId, cancellationToken);
        if (application is null || application.CandidateId != request.CandidateId)
            return null;

        return await _offerReadService.GetForApplication(request.JobApplicationId, cancellationToken);
    }
}
