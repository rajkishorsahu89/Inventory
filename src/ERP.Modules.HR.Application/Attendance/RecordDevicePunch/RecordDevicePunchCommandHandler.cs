using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.RecordDevicePunch;

// Every punch is logged regardless of outcome (decision 5 of the biometric-devices
// plan) — an unmapped deviceUserId is still real signal ("the device is reaching
// us, but this badge isn't linked to an employee yet"), not an error. Employee
// mapping resolution (and the actual AttendanceRecord fold) lands in Phase 2; until
// then every punch is correctly logged as unmapped.
public class RecordDevicePunchCommandHandler : IRequestHandler<RecordDevicePunchCommand, RecordDevicePunchResult>
{
    private readonly IBiometricDeviceRepository _deviceRepository;
    private readonly IBiometricPunchEventRepository _punchEventRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RecordDevicePunchCommandHandler(
        IBiometricDeviceRepository deviceRepository,
        IBiometricPunchEventRepository punchEventRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _deviceRepository = deviceRepository;
        _punchEventRepository = punchEventRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<RecordDevicePunchResult> Handle(RecordDevicePunchCommand request, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetById(request.DeviceId, cancellationToken)
            ?? throw new DomainException("Unknown device.");

        Guid? employeeId = null; // TODO(Phase 2): resolve via IEmployeeDeviceMappingRepository.

        var punchEvent = BiometricPunchEvent.Record(_tenantContext.TenantId, device.Id, request.DeviceUserId, request.PunchAt, employeeId);
        await _punchEventRepository.Add(punchEvent, cancellationToken);

        device.RecordSync();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RecordDevicePunchResult(Mapped: employeeId is not null);
    }
}
