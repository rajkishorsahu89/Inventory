using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForDate;

public class GetAttendanceForDateQueryHandler
    : IRequestHandler<GetAttendanceForDateQuery, IReadOnlyList<AttendanceRecordDto>>
{
    private readonly IAttendanceReadService _attendanceReadService;

    public GetAttendanceForDateQueryHandler(IAttendanceReadService attendanceReadService)
    {
        _attendanceReadService = attendanceReadService;
    }

    public Task<IReadOnlyList<AttendanceRecordDto>> Handle(GetAttendanceForDateQuery request, CancellationToken cancellationToken)
        => _attendanceReadService.GetForDate(request.Date, cancellationToken);
}
