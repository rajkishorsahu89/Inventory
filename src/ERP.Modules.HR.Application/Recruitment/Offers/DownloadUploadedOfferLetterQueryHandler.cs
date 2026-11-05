using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class DownloadUploadedOfferLetterQueryHandler : IRequestHandler<DownloadUploadedOfferLetterQuery, Stream?>
{
    private readonly IOfferRepository _repository;
    private readonly IOfferLetterStorage _storage;

    public DownloadUploadedOfferLetterQueryHandler(IOfferRepository repository, IOfferLetterStorage storage)
    {
        _repository = repository;
        _storage = storage;
    }

    public async Task<Stream?> Handle(DownloadUploadedOfferLetterQuery request, CancellationToken cancellationToken)
    {
        var offer = await _repository.GetById(request.OfferId, cancellationToken);
        if (offer?.OfferLetterStorageKey is null)
            return null;

        return await _storage.Open(offer.OfferLetterStorageKey, cancellationToken);
    }
}
