using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceRecord;

public class GetAttendanceRecordQueryHandler : IRequestHandler<GetAttendanceRecordQuery, AttendanceRecordDto?>
{
    private readonly IAttendanceReadService _attendanceReadService;

    public GetAttendanceRecordQueryHandler(IAttendanceReadService attendanceReadService)
    {
        _attendanceReadService = attendanceReadService;
    }

    public Task<AttendanceRecordDto?> Handle(GetAttendanceRecordQuery request, CancellationToken cancellationToken)
        => _attendanceReadService.GetById(request.RecordId, cancellationToken);
}
