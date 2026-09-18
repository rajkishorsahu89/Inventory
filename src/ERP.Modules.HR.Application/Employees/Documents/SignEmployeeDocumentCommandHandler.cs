using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Employees.Documents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class SignEmployeeDocumentCommandHandler : IRequestHandler<SignEmployeeDocumentCommand>
{
    private readonly IEmployeeDocumentRepository _documentRepository;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public SignEmployeeDocumentCommandHandler(
        IEmployeeDocumentRepository documentRepository, ICurrentUserContext currentUser, IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SignEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetById(request.DocumentId, cancellationToken);
        if (document is null || document.EmployeeId != request.EmployeeId)
            throw new DomainException("Document not found.");

        document.Sign(_currentUser.UserId, request.SignatureName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
