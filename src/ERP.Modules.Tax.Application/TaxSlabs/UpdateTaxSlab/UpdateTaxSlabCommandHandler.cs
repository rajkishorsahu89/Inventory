using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.UpdateTaxSlab;

public class UpdateTaxSlabCommandHandler : IRequestHandler<UpdateTaxSlabCommand>
{
    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTaxSlabCommandHandler(ITaxSlabRepository taxSlabRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _taxSlabRepository = taxSlabRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var slab = await _taxSlabRepository.GetById(request.TaxSlabId, cancellationToken)
            ?? throw new DomainException("Tax slab not found.");

        // FY and Regime are fixed at creation — a slab doesn't move between scopes,
        // only its bracket boundaries/rate can be edited.
        var existing = await _taxSlabRepository.GetForTenant(_tenantContext.TenantId, slab.FinancialYearStartYear, slab.Regime, cancellationToken);
        if (existing.Any(s => s.Id != request.TaxSlabId && s.Overlaps(slab.FinancialYearStartYear, slab.Regime, request.MinIncome, request.MaxIncome)))
            throw new DomainException("This income range overlaps with an existing tax slab for this financial year and regime.");

        slab.Update(request.MinIncome, request.MaxIncome, request.Rate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
