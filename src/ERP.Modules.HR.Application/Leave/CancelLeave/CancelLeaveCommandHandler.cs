using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Persistence;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.CancelLeave;

public class CancelLeaveCommandHandler : IRequestHandler<CancelLeaveCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CancelLeaveCommandHandler(ILeaveRequestRepository leaveRequestRepository, IUnitOfWork unitOfWork)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CancelLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetById(request.LeaveRequestId, cancellationToken)
            ?? throw new DomainException("Leave request not found.");

        leaveRequest.Cancel();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
