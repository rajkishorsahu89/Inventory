using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProofDocuments.SubmitProofs;

public class SubmitProofsCommandHandler : IRequestHandler<SubmitProofsCommand>
{
    private readonly IEmployeeProofSubmissionRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitProofsCommandHandler(
        IEmployeeProofSubmissionRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SubmitProofsCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByEmployeeAndYear(request.EmployeeId, request.FinancialYearStartYear, cancellationToken);
        if (existing is null)
        {
            var submission = EmployeeProofSubmission.CreateDraft(_tenantContext.TenantId, request.EmployeeId, request.FinancialYearStartYear);
            submission.Submit();
            _repository.Add(submission);
        }
        else
        {
            existing.Submit();
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
