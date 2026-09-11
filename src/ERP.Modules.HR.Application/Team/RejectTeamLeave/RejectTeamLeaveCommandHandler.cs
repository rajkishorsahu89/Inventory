using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Team.RejectTeamLeave;

// Manager-scoped counterpart to Leave.RejectLeaveCommandHandler — see
// ApproveTeamLeaveCommandHandler for why the manager check lives here.
public class RejectTeamLeaveCommandHandler : IRequestHandler<RejectTeamLeaveCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public RejectTeamLeaveCommandHandler(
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

    public async Task Handle(RejectTeamLeaveCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var leaveRequest = await _leaveRequestRepository.GetById(request.LeaveRequestId, cancellationToken)
            ?? throw new DomainException("Leave request not found.");

        var employee = await _employeeReadService.GetById(leaveRequest.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (employee.ManagerId != me.Id)
            throw new DomainException("You are not this employee's manager.");

        leaveRequest.Reject(_currentUserContext.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
