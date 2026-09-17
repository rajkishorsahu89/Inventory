using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.CreateProfessionalTaxSlab;

public class CreateProfessionalTaxSlabCommandHandler : IRequestHandler<CreateProfessionalTaxSlabCommand, Guid>
{
    private readonly IProfessionalTaxSlabRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProfessionalTaxSlabCommandHandler(IProfessionalTaxSlabRepository repository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateProfessionalTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetForTenant(_tenantContext.TenantId, request.State, cancellationToken);
        if (existing.Any(s => s.Overlaps(request.State, request.MinIncome, request.MaxIncome)))
            throw new DomainException("This income range overlaps with an existing Professional Tax slab for this state.");

        var slab = ProfessionalTaxSlab.Create(_tenantContext.TenantId, request.State, request.MinIncome, request.MaxIncome, request.Amount);
        await _repository.Add(slab, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return slab.Id;
    }
}
