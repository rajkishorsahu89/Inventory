using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.Persistence;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RejectLeave;

public class RejectLeaveCommandHandler : IRequestHandler<RejectLeaveCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RejectLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetById(request.LeaveRequestId, cancellationToken)
            ?? throw new DomainException("Leave request not found.");

        leaveRequest.Reject(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
