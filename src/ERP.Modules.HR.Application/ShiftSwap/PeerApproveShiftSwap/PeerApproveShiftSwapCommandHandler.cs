using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.ShiftSwap;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.PeerApproveShiftSwap;

public class PeerApproveShiftSwapCommandHandler : IRequestHandler<PeerApproveShiftSwapCommand>
{
    private readonly IShiftSwapRequestRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public PeerApproveShiftSwapCommandHandler(IShiftSwapRequestRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(PeerApproveShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var swap = await _repository.GetByIdAsync(request.RequestId, cancellationToken)
            ?? throw new DomainException("Shift swap request not found.");
        swap.PeerApprove();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
