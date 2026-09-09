using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;

public class GetAttendanceForEmployeeQueryHandler
    : IRequestHandler<GetAttendanceForEmployeeQuery, IReadOnlyList<AttendanceRecordDto>>
{
    private readonly IAttendanceReadService _attendanceReadService;

    public GetAttendanceForEmployeeQueryHandler(IAttendanceReadService attendanceReadService)
    {
        _attendanceReadService = attendanceReadService;
    }

    public Task<IReadOnlyList<AttendanceRecordDto>> Handle(GetAttendanceForEmployeeQuery request, CancellationToken cancellationToken)
        => _attendanceReadService.GetForEmployee(request.EmployeeId, cancellationToken);
}
