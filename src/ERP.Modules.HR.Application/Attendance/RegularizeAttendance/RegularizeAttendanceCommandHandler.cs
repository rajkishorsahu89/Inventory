using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.RegularizeAttendance;

public class RegularizeAttendanceCommandHandler : IRequestHandler<RegularizeAttendanceCommand>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RegularizeAttendanceCommandHandler(IAttendanceRepository attendanceRepository, IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RegularizeAttendanceCommand request, CancellationToken cancellationToken)
    {
        var record = await _attendanceRepository.GetById(request.AttendanceRecordId, cancellationToken)
            ?? throw new DomainException("Attendance record not found.");

        record.Regularize(request.CheckInAt, request.CheckOutAt);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
