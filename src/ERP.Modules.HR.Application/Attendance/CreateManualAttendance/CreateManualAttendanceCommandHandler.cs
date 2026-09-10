using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CreateManualAttendance;

public class CreateManualAttendanceCommandHandler : IRequestHandler<CreateManualAttendanceCommand, Guid>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateManualAttendanceCommandHandler(
        IAttendanceRepository attendanceRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateManualAttendanceCommand request, CancellationToken cancellationToken)
    {
        var existing = await _attendanceRepository.GetByEmployeeAndDate(request.EmployeeId, request.Date, cancellationToken);
        if (existing is not null)
            throw new DomainException("This employee already has an attendance record for that date.");

        var record = AttendanceRecord.CreateManual(
            _tenantContext.TenantId, request.EmployeeId, request.Date, request.CheckInAt, request.CheckOutAt, request.Source);

        await _attendanceRepository.Add(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return record.Id;
    }
}
