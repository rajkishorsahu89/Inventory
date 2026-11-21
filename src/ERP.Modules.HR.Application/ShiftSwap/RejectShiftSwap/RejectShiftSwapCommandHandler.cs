using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.ShiftSwap;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.RejectShiftSwap;

public class RejectShiftSwapCommandHandler : IRequestHandler<RejectShiftSwapCommand>
{
    private readonly IShiftSwapRequestRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectShiftSwapCommandHandler(
        IShiftSwapRequestRepository repository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var swap = await _repository.GetByIdAsync(request.RequestId, cancellationToken)
            ?? throw new DomainException("Shift swap request not found.");
        swap.Reject(_currentUserContext.UserId, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
