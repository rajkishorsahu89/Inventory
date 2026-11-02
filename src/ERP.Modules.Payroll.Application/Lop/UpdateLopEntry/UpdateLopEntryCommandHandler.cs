using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Lop;
using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.UpdateLopEntry;

public class UpdateLopEntryCommandHandler : IRequestHandler<UpdateLopEntryCommand>
{
    private readonly ILopEntryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLopEntryCommandHandler(ILopEntryRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateLopEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("LOP entry not found.");

        entry.Update(request.LopDays, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
