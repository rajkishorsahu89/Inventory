using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using MediatR;

namespace ERP.Modules.Tax.Application.ProfessionalTaxSlabs.DeleteProfessionalTaxSlab;

public class DeleteProfessionalTaxSlabCommandHandler : IRequestHandler<DeleteProfessionalTaxSlabCommand>
{
    private readonly IProfessionalTaxSlabRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteProfessionalTaxSlabCommandHandler(IProfessionalTaxSlabRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteProfessionalTaxSlabCommand request, CancellationToken cancellationToken)
    {
        var slab = await _repository.GetById(request.ProfessionalTaxSlabId, cancellationToken)
            ?? throw new DomainException("Professional Tax slab not found.");

        await _repository.Remove(slab, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
