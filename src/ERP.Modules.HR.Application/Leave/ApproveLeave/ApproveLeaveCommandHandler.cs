using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees.GetEmployeeUserId;
using ERP.Modules.HR.Domain.Leave;
using ERP.Platform.Notifications;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.ApproveLeave;

public class ApproveLeaveCommandHandler : IRequestHandler<ApproveLeaveCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notifications;
    private readonly ISender _sender;

    public ApproveLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ICurrentUserContext currentUserContext,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        INotificationService notifications,
        ISender sender)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _currentUserContext = currentUserContext;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _sender = sender;
    }

    public async Task Handle(ApproveLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetById(request.LeaveRequestId, cancellationToken)
            ?? throw new DomainException("Leave request not found.");

        leaveRequest.Approve(_currentUserContext.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Notify the employee — best-effort; a missing user link must not roll back the approval
        var userId = await _sender.Send(new GetEmployeeUserIdQuery(leaveRequest.EmployeeId), cancellationToken);
        if (userId is not null)
        {
            var days = leaveRequest.StartDate == leaveRequest.EndDate
                ? leaveRequest.StartDate.ToString("d MMM")
                : $"{leaveRequest.StartDate:d MMM} – {leaveRequest.EndDate:d MMM}";

            await _notifications.Create(
                _tenantContext.TenantId,
                userId.Value,
                "Leave approved",
                $"Your {leaveRequest.LeaveType} leave request ({days}) has been approved.",
                "/ess/my-leave",
                NotificationCategory.LeaveDecision,
                cancellationToken);
        }
    }
}
