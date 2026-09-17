using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.RecordDevicePunch;

// Every punch is logged regardless of outcome (decision 5 of the biometric-devices
// plan) — an unmapped deviceUserId is still real signal ("the device is reaching
// us, but this badge isn't linked to an employee yet"), not an error.
//
// A mapped punch folds into the day's AttendanceRecord via FoldBiometricPunch,
// which pairs punches into sessions by alternation (open/close) so a lunch break
// or a mid-day site visit shows up as two sessions instead of one [min, max] span.
//
// When the caller supplies a DeviceEventId, a punch that's already been recorded
// for this device+event is a retry (a real failure mode after a network hiccup),
// not a second genuine punch — it's dropped before folding/logging so it can't
// spuriously toggle session state, but RecordSync still runs since the device did
// genuinely reach us.
public class RecordDevicePunchCommandHandler : IRequestHandler<RecordDevicePunchCommand, RecordDevicePunchResult>
{
    private readonly IBiometricDeviceRepository _deviceRepository;
    private readonly IBiometricPunchEventRepository _punchEventRepository;
    private readonly IEmployeeDeviceMappingRepository _mappingRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RecordDevicePunchCommandHandler(
        IBiometricDeviceRepository deviceRepository,
        IBiometricPunchEventRepository punchEventRepository,
        IEmployeeDeviceMappingRepository mappingRepository,
        IAttendanceRepository attendanceRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _deviceRepository = deviceRepository;
        _punchEventRepository = punchEventRepository;
        _mappingRepository = mappingRepository;
        _attendanceRepository = attendanceRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<RecordDevicePunchResult> Handle(RecordDevicePunchCommand request, CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetById(request.DeviceId, cancellationToken)
            ?? throw new DomainException("Unknown device.");

        if (request.DeviceEventId is not null)
        {
            var duplicate = await _punchEventRepository.GetByDeviceAndEventId(device.Id, request.DeviceEventId, cancellationToken);
            if (duplicate is not null)
            {
                device.RecordSync();
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return new RecordDevicePunchResult(Mapped: duplicate.Mapped);
            }
        }

        var mapping = await _mappingRepository.GetByDeviceAndDeviceUserId(device.Id, request.DeviceUserId, cancellationToken);
        var employeeId = mapping?.EmployeeId;

        if (employeeId is not null)
            await FoldIntoAttendance(employeeId.Value, request.PunchAt, cancellationToken);

        var punchEvent = BiometricPunchEvent.Record(
            _tenantContext.TenantId, device.Id, request.DeviceUserId, request.PunchAt, employeeId, request.DeviceEventId);
        await _punchEventRepository.Add(punchEvent, cancellationToken);

        device.RecordSync();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RecordDevicePunchResult(Mapped: employeeId is not null);
    }

    private async Task FoldIntoAttendance(Guid employeeId, DateTime punchAt, CancellationToken cancellationToken)
    {
        var date = DateOnly.FromDateTime(punchAt);
        var existing = await _attendanceRepository.GetByEmployeeAndDate(employeeId, date, cancellationToken);

        if (existing is null)
        {
            var record = AttendanceRecord.CreateManual(
                _tenantContext.TenantId, employeeId, date, checkInAt: punchAt, checkOutAt: null, AttendanceSource.Biometric);
            await _attendanceRepository.Add(record, cancellationToken);
            return;
        }

        existing.FoldBiometricPunch(punchAt);
    }
}
