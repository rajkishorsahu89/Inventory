using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.ShiftRota;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftRota.DeleteShiftRotaEntry;

public class DeleteShiftRotaEntryCommandHandler : IRequestHandler<DeleteShiftRotaEntryCommand>
{
    private readonly IShiftRotaRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteShiftRotaEntryCommandHandler(IShiftRotaRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteShiftRotaEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Rota entry not found.");

        _repository.Remove(entry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
