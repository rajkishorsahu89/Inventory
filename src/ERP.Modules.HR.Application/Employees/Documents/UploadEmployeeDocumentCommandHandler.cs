using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Employees.Documents;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.Documents;

public class UploadEmployeeDocumentCommandHandler : IRequestHandler<UploadEmployeeDocumentCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeDocumentRepository _documentRepository;
    private readonly IEmployeeDocumentStorage _storage;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UploadEmployeeDocumentCommandHandler(
        IEmployeeRepository employeeRepository,
        IEmployeeDocumentRepository documentRepository,
        IEmployeeDocumentStorage storage,
        ITenantContext tenantContext,
        ICurrentUserContext currentUser,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _documentRepository = documentRepository;
        _storage = storage;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(UploadEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var category = Enum.Parse<EmployeeDocumentCategory>(request.Category, ignoreCase: true);
        var extension = Path.GetExtension(request.FileName);

        var storageKey = await _storage.Save(
            _tenantContext.TenantId, request.EmployeeId, extension, request.Content, cancellationToken);

        var document = EmployeeDocument.Upload(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.FileName,
            request.ContentType,
            request.SizeBytes,
            category,
            storageKey,
            _currentUser.UserId,
            request.RequiresSignature);

        await _documentRepository.Add(document, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return document.Id;
    }
}
