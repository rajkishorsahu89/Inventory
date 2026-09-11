using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Team.ApproveTeamLeave;

// The manager-scoped counterpart to Leave.ApproveLeaveCommandHandler — that one
// (gated by the org-wide Leave.Approve permission) approves any employee's request
// unconditionally; this one (gated by Leave.ApproveTeam) additionally requires the
// caller to actually be the request's employee's manager, checked here rather than
// left to the client to only show requests it's allowed to act on.
public class ApproveTeamLeaveCommandHandler : IRequestHandler<ApproveTeamLeaveCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveTeamLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeReadService employeeReadService,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeReadService = employeeReadService;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ApproveTeamLeaveCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var leaveRequest = await _leaveRequestRepository.GetById(request.LeaveRequestId, cancellationToken)
            ?? throw new DomainException("Leave request not found.");

        var employee = await _employeeReadService.GetById(leaveRequest.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (employee.ManagerId != me.Id)
            throw new DomainException("You are not this employee's manager.");

        leaveRequest.Approve(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
