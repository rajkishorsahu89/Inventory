using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Lop;
using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.DeleteLopEntry;

public class DeleteLopEntryCommandHandler : IRequestHandler<DeleteLopEntryCommand>
{
    private readonly ILopEntryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteLopEntryCommandHandler(ILopEntryRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteLopEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("LOP entry not found.");

        await _repository.Remove(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
