using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.EncashLeave;

// Creates a LeaveEncashmentRequest with Pending status. The payout amount is
// calculated during Full & Final settlement when the payroll module processes it.
public class EncashLeaveCommandHandler : IRequestHandler<EncashLeaveCommand, Guid>
{
    private readonly ILeaveEncashmentRequestRepository _encashmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public EncashLeaveCommandHandler(
        ILeaveEncashmentRequestRepository encashmentRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _encashmentRepository = encashmentRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(EncashLeaveCommand request, CancellationToken cancellationToken)
    {
        var encashmentRequest = LeaveEncashmentRequest.Create(
            _tenantContext.TenantId, request.EmployeeId, request.LeaveType, request.Days);

        await _encashmentRepository.Add(encashmentRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return encashmentRequest.Id;
    }
}
