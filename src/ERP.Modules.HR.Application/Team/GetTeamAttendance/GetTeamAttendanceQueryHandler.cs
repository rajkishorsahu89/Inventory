using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetTeamAttendance;

public class GetTeamAttendanceQueryHandler : IRequestHandler<GetTeamAttendanceQuery, IReadOnlyList<AttendanceRecordDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IAttendanceReadService _attendanceReadService;
    private readonly ICurrentUserContext _currentUserContext;

    public GetTeamAttendanceQueryHandler(
        IEmployeeReadService employeeReadService,
        IAttendanceReadService attendanceReadService,
        ICurrentUserContext currentUserContext)
    {
        _employeeReadService = employeeReadService;
        _attendanceReadService = attendanceReadService;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> Handle(GetTeamAttendanceQuery request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);
        var reports = await _employeeReadService.GetByManagerId(me.Id, cancellationToken);
        var reportIds = reports.Select(r => r.Id).ToList();

        return reportIds.Count == 0
            ? []
            : await _attendanceReadService.GetForEmployeesAndDate(reportIds, request.Date, cancellationToken);
    }
}
