using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.ShiftSwap;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.ManagerApproveShiftSwap;

public class ManagerApproveShiftSwapCommandHandler : IRequestHandler<ManagerApproveShiftSwapCommand>
{
    private readonly IShiftSwapRequestRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ManagerApproveShiftSwapCommandHandler(
        IShiftSwapRequestRepository repository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ManagerApproveShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var swap = await _repository.GetByIdAsync(request.RequestId, cancellationToken)
            ?? throw new DomainException("Shift swap request not found.");
        swap.ManagerApprove(_currentUserContext.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
