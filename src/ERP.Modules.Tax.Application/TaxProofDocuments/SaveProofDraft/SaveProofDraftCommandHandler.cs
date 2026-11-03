using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.SaveProofDraft;

public class SaveProofDraftCommandHandler : IRequestHandler<SaveProofDraftCommand>
{
    private readonly IEmployeeProofSubmissionRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SaveProofDraftCommandHandler(
        IEmployeeProofSubmissionRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SaveProofDraftCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByEmployeeAndYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
        if (existing is null)
        {
            var submission = EmployeeProofSubmission.CreateDraft(_tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear);
            _repository.Add(submission);
        }
        else
        {
            existing.SaveDraft();
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
