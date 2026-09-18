using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Holidays;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceSummary;

// Org-wide "how well is attendance tracking going this month" figure for the
// Reports dashboard. There's no historical headcount snapshot in this codebase
// (Employee only carries a current Status), so ActiveEmployeeCount is "active
// right now", not "active on each day of the range" — a known approximation for
// employees who joined or offboarded mid-month, acceptable for a summary figure
// but not for anything that needs to be exact.
public class GetAttendanceSummaryQueryHandler : IRequestHandler<GetAttendanceSummaryQuery, AttendanceSummaryDto>
{
    private readonly IAttendanceReadService _attendanceReadService;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IHolidayRepository _holidayRepository;

    public GetAttendanceSummaryQueryHandler(
        IAttendanceReadService attendanceReadService,
        IEmployeeReadService employeeReadService,
        IHolidayRepository holidayRepository)
    {
        _attendanceReadService = attendanceReadService;
        _employeeReadService = employeeReadService;
        _holidayRepository = holidayRepository;
    }

    public async Task<AttendanceSummaryDto> Handle(GetAttendanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var monthStart = new DateOnly(request.Year, request.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var elapsedEnd = monthEnd < today ? monthEnd : today;

        var employees = await _employeeReadService.GetAll(cancellationToken);
        var activeCount = employees.Count(e => e.Status == "Active");

        if (elapsedEnd < monthStart || activeCount == 0)
            return new AttendanceSummaryDto(request.Year, request.Month, 0, activeCount, 0, 0);

        var holidays = await _holidayRepository.GetDatesBetween(monthStart, elapsedEnd, cancellationToken);
        var workingDays = LeaveDayCalculator.CountChargeableDays(monthStart, elapsedEnd, holidays);
        var presentDays = await _attendanceReadService.GetPresentDaysCount(monthStart, elapsedEnd, cancellationToken);

        var possibleSlots = workingDays * activeCount;
        var rate = possibleSlots > 0 ? Math.Min(100m, Math.Round(100m * presentDays / possibleSlots, 1)) : 0;

        return new AttendanceSummaryDto(request.Year, request.Month, workingDays, activeCount, presentDays, rate);
    }
}
