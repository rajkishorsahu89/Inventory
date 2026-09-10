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

        var existing = await _taxSlabRepository.GetAllForTenant(_tenantContext.TenantId, cancellationToken);
        if (existing.Any(s => s.Id != request.TaxSlabId && s.Overlaps(request.MinIncome, request.MaxIncome)))
            throw new DomainException("This income range overlaps with an existing tax slab.");

        slab.Update(request.MinIncome, request.MaxIncome, request.Rate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
