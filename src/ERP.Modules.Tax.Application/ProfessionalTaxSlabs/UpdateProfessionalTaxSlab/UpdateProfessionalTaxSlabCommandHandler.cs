using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.UpdateProfessionalTaxSlab;

public class UpdateProfessionalTaxSlabCommandHandler : IRequestHandler<UpdateProfessionalTaxSlabCommand>
{
    private readonly IProfessionalTaxSlabRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProfessionalTaxSlabCommandHandler(IProfessionalTaxSlabRepository repository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateProfessionalTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var slab = await _repository.GetById(request.ProfessionalTaxSlabId, cancellationToken)
            ?? throw new DomainException("Professional Tax slab not found.");

        // State is fixed at creation — a slab doesn't move between states, only its
        // bracket boundaries/amount can be edited.
        var existing = await _repository.GetForTenant(_tenantContext.TenantId, slab.State, cancellationToken);
        if (existing.Any(s => s.Id != request.ProfessionalTaxSlabId && s.Overlaps(slab.State, request.MinIncome, request.MaxIncome)))
            throw new DomainException("This income range overlaps with an existing Professional Tax slab for this state.");

        slab.Update(request.MinIncome, request.MaxIncome, request.Amount);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
