using ERP.Modules.HR.Application;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Offers;

public class UploadOfferLetterCommandHandler : IRequestHandler<UploadOfferLetterCommand>
{
    private readonly IOfferRepository _repository;
    private readonly IOfferLetterStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public UploadOfferLetterCommandHandler(IOfferRepository repository, IOfferLetterStorage storage, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UploadOfferLetterCommand request, CancellationToken cancellationToken)
    {
        var offer = await _repository.GetById(request.OfferId, cancellationToken)
            ?? throw new InvalidOperationException($"Offer {request.OfferId} not found.");

        var storageKey = await _storage.Save(request.TenantId, request.OfferId, request.FileExtension, request.Content, cancellationToken);
        offer.AttachLetter(storageKey, request.OriginalFileName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
