using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class GetOfferForApplicationQueryHandler : IRequestHandler<GetOfferForApplicationQuery, OfferDto?>
{
    private readonly IOfferReadService _offerReadService;

    public GetOfferForApplicationQueryHandler(IOfferReadService offerReadService)
    {
        _offerReadService = offerReadService;
    }

    public Task<OfferDto?> Handle(GetOfferForApplicationQuery request, CancellationToken cancellationToken)
        => _offerReadService.GetForApplication(request.JobApplicationId, cancellationToken);
}
