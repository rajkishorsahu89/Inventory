using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxDeclarationWindows;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxDeclarationWindows.OpenDeclarationWindow;

public class OpenDeclarationWindowCommandHandler : IRequestHandler<OpenDeclarationWindowCommand, Guid>
{
    private readonly ITaxDeclarationWindowRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    public OpenDeclarationWindowCommandHandler(
        ITaxDeclarationWindowRepository repository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    public async Task<Guid> Handle(OpenDeclarationWindowCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetActiveForFinancialYear(request.FinancialYearStartYear, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException($"A declaration window for FY {request.FinancialYearStartYear}-{request.FinancialYearStartYear + 1} is already open.");

        var window = TaxDeclarationWindow.Open(_tenantContext.TenantId, request.FinancialYearStartYear, request.OpenedByUserId, request.StartsAt, request.EndsAt);
        await _repository.Add(window, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return window.Id;
    }
}
