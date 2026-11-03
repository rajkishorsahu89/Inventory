using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.UpdateProofDocumentReference;

public class UpdateProofDocumentReferenceCommandHandler : IRequestHandler<UpdateProofDocumentReferenceCommand>
{
    private readonly ITaxProofDocumentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProofDocumentReferenceCommandHandler(ITaxProofDocumentRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateProofDocumentReferenceCommand request, CancellationToken cancellationToken)
    {
        var doc = await _repository.GetById(request.DocumentId, cancellationToken)
            ?? throw new DomainException("Proof document not found.");

        if (doc.EmployeeId != request.EmployeeId)
            throw new DomainException("Access denied.");

        doc.UpdateReferenceNumber(request.ReferenceNumber);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
