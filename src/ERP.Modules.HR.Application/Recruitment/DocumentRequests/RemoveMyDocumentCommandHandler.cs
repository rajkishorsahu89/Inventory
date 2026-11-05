using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public class RemoveMyDocumentCommandHandler : IRequestHandler<RemoveMyDocumentCommand>
{
    private readonly ICandidateDocumentRequestRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveMyDocumentCommandHandler(ICandidateDocumentRequestRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RemoveMyDocumentCommand request, CancellationToken cancellationToken)
    {
        var docRequest = await _repository.GetById(request.RequestId, cancellationToken)
            ?? throw new DomainException("Document request not found.");

        if (docRequest.CandidateId != request.CandidateId)
            throw new DomainException("You are not authorised to modify this document request.");

        docRequest.ClearUpload();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
