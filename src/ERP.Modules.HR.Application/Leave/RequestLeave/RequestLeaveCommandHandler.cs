using ERP.BuildingBlocks.MultiTenancy;
using ERP.BuildingBlocks.Persistence;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RequestLeave;

public class RequestLeaveCommandHandler : IRequestHandler<RequestLeaveCommand, Guid>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RequestLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(RequestLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = LeaveRequest.Request(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.LeaveType,
            request.StartDate,
            request.EndDate,
            request.Reason);

        await _leaveRequestRepository.Add(leaveRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return leaveRequest.Id;
    }
}
