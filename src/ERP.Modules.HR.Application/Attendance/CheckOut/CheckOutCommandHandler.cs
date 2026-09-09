using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Persistence;
using ERP.Modules.HR.Domain.Attendance;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.CheckOut;

public class CheckOutCommandHandler : IRequestHandler<CheckOutCommand>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CheckOutCommandHandler(IAttendanceRepository attendanceRepository, IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CheckOutCommand request, CancellationToken cancellationToken)
    {
        var record = await _attendanceRepository.GetById(request.AttendanceRecordId, cancellationToken)
            ?? throw new DomainException("Attendance record not found.");

        record.CheckOut();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
