using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.GeoFencing;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public class CheckInCommandHandler : IRequestHandler<CheckInCommand, Guid>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IGeoFenceZoneRepository _geoFenceZoneRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CheckInCommandHandler(
        IAttendanceRepository attendanceRepository,
        IGeoFenceZoneRepository geoFenceZoneRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _geoFenceZoneRepository = geoFenceZoneRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CheckInCommand request, CancellationToken cancellationToken)
    {
        // Geo-fence validation: if the org has active zones, the check-in must
        // originate from within at least one of them. Biometric punches are
        // exempt — the device is physically at the org's premises.
        if (request.Source != AttendanceSource.Biometric)
        {
            var activeZones = await _geoFenceZoneRepository.GetActive(cancellationToken);
            if (activeZones.Count > 0)
            {
                if (request.Latitude is null || request.Longitude is null)
                    throw new DomainException("Location is required for check-in — please allow location access.");

                var inZone = activeZones.Any(z => z.Contains(request.Latitude.Value, request.Longitude.Value));
                if (!inZone)
                    throw new DomainException("Check-in denied — you are not within an authorised geo-fence zone.");
            }
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var existing = await _attendanceRepository.GetByEmployeeAndDate(request.EmployeeId, today, cancellationToken);
        if (existing is not null)
        {
            existing.Resume();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return existing.Id;
        }

        var record = AttendanceRecord.CheckIn(_tenantContext.TenantId, request.EmployeeId, today, request.Source);

        await _attendanceRepository.Add(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}
