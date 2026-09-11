using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees.Documents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class DeleteEmployeeDocumentCommandHandler : IRequestHandler<DeleteEmployeeDocumentCommand>
{
    private readonly IEmployeeDocumentRepository _documentRepository;
    private readonly IEmployeeDocumentStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteEmployeeDocumentCommandHandler(
        IEmployeeDocumentRepository documentRepository, IEmployeeDocumentStorage storage, IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetById(request.DocumentId, cancellationToken);
        if (document is null || document.EmployeeId != request.EmployeeId)
            throw new DomainException("Document not found.");

        await _documentRepository.Remove(document, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _storage.Delete(document.StorageKey, cancellationToken);
    }
}
