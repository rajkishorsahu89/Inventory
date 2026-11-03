using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.ReviewProofDocument;

public class ReviewProofDocumentCommandHandler : IRequestHandler<ReviewProofDocumentCommand>
{
    private readonly ITaxProofDocumentRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ReviewProofDocumentCommandHandler(
        ITaxProofDocumentRepository repository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReviewProofDocumentCommand request, CancellationToken cancellationToken)
    {
        var doc = await _repository.GetById(request.DocumentId, cancellationToken)
            ?? throw new DomainException("Proof document not found.");

        if (request.Action == ProofDocumentReviewAction.Accept)
            doc.Accept(_currentUserContext.UserId);
        else if (request.Action == ProofDocumentReviewAction.Reject)
            doc.Reject(_currentUserContext.UserId, request.Note);
        else
            doc.RequestResubmit(_currentUserContext.UserId, request.Note);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
