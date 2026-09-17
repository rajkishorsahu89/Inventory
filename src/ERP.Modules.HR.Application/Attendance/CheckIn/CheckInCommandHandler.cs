using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckIn;

public class CheckInCommandHandler : IRequestHandler<CheckInCommand, Guid>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CheckInCommandHandler(
        IAttendanceRepository attendanceRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CheckInCommand request, CancellationToken cancellationToken)
    {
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
