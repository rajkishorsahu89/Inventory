using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.ProofUploadWindows;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.UploadProofDocument;

public class UploadProofDocumentCommandHandler : IRequestHandler<UploadProofDocumentCommand, Guid>
{
    private readonly ITaxProofDocumentRepository _repository;
    private readonly IProofUploadWindowRepository _windowRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    public UploadProofDocumentCommandHandler(
        ITaxProofDocumentRepository repository,
        IProofUploadWindowRepository windowRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext)
    {
        _repository = repository;
        _windowRepository = windowRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    public async Task<Guid> Handle(UploadProofDocumentCommand request, CancellationToken cancellationToken)
    {
        var window = await _windowRepository.GetActiveForFinancialYear(request.FinancialYearStartYear, cancellationToken);
        if (window is null || !window.IsOpen)
            throw new InvalidOperationException("No proof upload window is currently open for this financial year.");

        var doc = TaxProofDocument.Upload(
            _tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear,
            request.Category, request.FileName, request.ContentType, request.Content, request.UploadedByUserId,
            request.Month, request.Year, request.ReferenceNumber);

        await _repository.Add(doc, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return doc.Id;
    }
}
