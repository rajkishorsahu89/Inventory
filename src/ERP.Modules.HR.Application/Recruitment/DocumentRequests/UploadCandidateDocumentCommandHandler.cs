using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public class UploadCandidateDocumentCommandHandler : IRequestHandler<UploadCandidateDocumentCommand>
{
    private readonly ICandidateDocumentRequestRepository _repository;
    private readonly ICandidateDocumentStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public UploadCandidateDocumentCommandHandler(
        ICandidateDocumentRequestRepository repository,
        ICandidateDocumentStorage storage,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UploadCandidateDocumentCommand request, CancellationToken cancellationToken)
    {
        var docRequest = await _repository.GetById(request.RequestId, cancellationToken)
            ?? throw new DomainException("Document request not found.");

        if (docRequest.CandidateId != request.CandidateId)
            throw new DomainException("You are not authorised to upload to this document request.");

        var extension = Path.GetExtension(request.FileName);
        var storageKey = await _storage.Save(docRequest.TenantId, request.CandidateId, extension, request.Content, cancellationToken);

        docRequest.MarkUploaded(storageKey, request.FileName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
