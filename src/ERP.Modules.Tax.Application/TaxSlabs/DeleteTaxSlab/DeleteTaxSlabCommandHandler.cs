using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxSlabs.DeleteTaxSlab;

public class DeleteTaxSlabCommandHandler : IRequestHandler<DeleteTaxSlabCommand>
{
    private readonly ITaxSlabRepository _taxSlabRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTaxSlabCommandHandler(ITaxSlabRepository taxSlabRepository, IUnitOfWork unitOfWork)
    {
        _taxSlabRepository = taxSlabRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var slab = await _taxSlabRepository.GetById(request.TaxSlabId, cancellationToken)
            ?? throw new DomainException("Tax slab not found.");

        await _taxSlabRepository.Remove(slab, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
