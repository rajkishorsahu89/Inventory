using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Attendance;
using ERP.Modules.HR.Domain.GeoFencing;
using ERP.Modules.HR.Domain.ShiftRota;
using ERP.Modules.HR.Domain.Shifts;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public class CheckInCommandHandler : IRequestHandler<CheckInCommand, Guid>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IGeoFenceZoneRepository _geoFenceZoneRepository;
    private readonly IShiftRotaRepository _shiftRotaRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CheckInCommandHandler(
        IAttendanceRepository attendanceRepository,
        IGeoFenceZoneRepository geoFenceZoneRepository,
        IShiftRotaRepository shiftRotaRepository,
        IShiftRepository shiftRepository,
        IEmployeeReadService employeeReadService,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _geoFenceZoneRepository = geoFenceZoneRepository;
        _shiftRotaRepository = shiftRotaRepository;
        _shiftRepository = shiftRepository;
        _employeeReadService = employeeReadService;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CheckInCommand request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (request.Source != AttendanceSource.Biometric)
        {
            // Fetch the employee once — used for both branch-scoped geo-fence and
            // shift rota fallback below.
            var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken);

            // Geo-fence: use branch-scoped zones when the employee has a branch
            // assigned, so a multi-site org can define separate zones per location.
            // Org-wide zones (BranchId == null) are always included.
            var activeZones = await _geoFenceZoneRepository.GetActiveForBranch(employee?.BranchId, cancellationToken);
            if (activeZones.Count > 0)
            {
                if (request.Latitude is null || request.Longitude is null)
                    throw new DomainException("Location is required for check-in — please allow location access.");

                var inZone = activeZones.Any(z => z.Contains(request.Latitude.Value, request.Longitude.Value));
                if (!inZone)
                    throw new DomainException("Check-in denied — you are not within an authorised geo-fence zone.");
            }

            // Shift window validation: if the employee has a shift assigned (rota
            // entry for today, or their default Employee.ShiftId), reject check-ins
            // that fall more than 2 hours outside the shift window.
            var rotaEntry = await _shiftRotaRepository.GetByEmployeeAndDate(request.EmployeeId, today, cancellationToken);

            Shift? shift = null;
            if (rotaEntry is not null)
                shift = await _shiftRepository.GetById(rotaEntry.ShiftId, cancellationToken);
            else if (employee?.ShiftId is not null)
                shift = await _shiftRepository.GetById(employee.ShiftId.Value, cancellationToken);

            if (shift is not null)
            {
                var nowTime = TimeOnly.FromDateTime(DateTime.UtcNow);
                // Allow check-in from 2 hours before shift start to 4 hours after shift start.
                var earliest = shift.StartTime.AddMinutes(-120);
                var latest = shift.StartTime.AddMinutes(240);
                if (nowTime < earliest || nowTime > latest)
                    throw new DomainException(
                        $"Check-in is outside your assigned shift window ({shift.StartTime:HH\\:mm} – {shift.EndTime:HH\\:mm}). Contact HR if you need an exception.");
            }
        }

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
