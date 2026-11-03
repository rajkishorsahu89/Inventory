using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.DeleteProofDocument;

public class DeleteProofDocumentCommandHandler : IRequestHandler<DeleteProofDocumentCommand>
{
    private readonly ITaxProofDocumentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteProofDocumentCommandHandler(ITaxProofDocumentRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteProofDocumentCommand request, CancellationToken cancellationToken)
    {
        var doc = await _repository.GetById(request.DocumentId, cancellationToken)
            ?? throw new InvalidOperationException("Document not found.");
        if (doc.EmployeeId != request.RequestedByEmployeeId)
            throw new InvalidOperationException("You can only delete your own documents.");
        _repository.Remove(doc);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
