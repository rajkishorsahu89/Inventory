using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.ProofUploadWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.ProofUploadWindows.OpenProofUploadWindow;

public class OpenProofUploadWindowCommandHandler : IRequestHandler<OpenProofUploadWindowCommand, Guid>
{
    private readonly IProofUploadWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    public OpenProofUploadWindowCommandHandler(
        IProofUploadWindowRepository repository, IUnitOfWork unitOfWork, ITenantContext tenantContext)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    public async Task<Guid> Handle(OpenProofUploadWindowCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetActiveForFinancialYear(request.FinancialYearStartYear, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException($"A proof upload window for FY {request.FinancialYearStartYear}-{request.FinancialYearStartYear + 1} already exists.");

        var window = ProofUploadWindow.Open(_tenantContext.TenantId, request.FinancialYearStartYear, request.OpenedByUserId, request.StartsAt, request.EndsAt);
        await _repository.Add(window, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return window.Id;
    }
}
