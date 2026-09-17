using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceSessionsForRecord;

public class GetAttendanceSessionsForRecordQueryHandler
    : IRequestHandler<GetAttendanceSessionsForRecordQuery, IReadOnlyList<AttendanceSessionDto>>
{
    private readonly IAttendanceReadService _attendanceReadService;

    public GetAttendanceSessionsForRecordQueryHandler(IAttendanceReadService attendanceReadService)
    {
        _attendanceReadService = attendanceReadService;
    }

    public Task<IReadOnlyList<AttendanceSessionDto>> Handle(GetAttendanceSessionsForRecordQuery request, CancellationToken cancellationToken)
        => _attendanceReadService.GetSessionsForRecord(request.AttendanceRecordId, cancellationToken);
}
