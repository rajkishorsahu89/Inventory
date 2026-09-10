using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.CreateTaxSlab;

public class CreateTaxSlabCommandHandler : IRequestHandler<CreateTaxSlabCommand, Guid>
{
    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTaxSlabCommandHandler(ITaxSlabRepository taxSlabRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _taxSlabRepository = taxSlabRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var existing = await _taxSlabRepository.GetAllForTenant(_tenantContext.TenantId, cancellationToken);
        if (existing.Any(s => s.Overlaps(request.MinIncome, request.MaxIncome)))
            throw new DomainException("This income range overlaps with an existing tax slab.");

        var slab = TaxSlab.Create(_tenantContext.TenantId, request.MinIncome, request.MaxIncome, request.Rate);
        await _taxSlabRepository.Add(slab, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return slab.Id;
    }
}
