using MediatR;

namespace ERP.Modules.HR.Application.Attendance.GetAttendanceSummary;

public record AttendanceSummaryDto(
    int Year,
    int Month,
    int WorkingDaysElapsed,
    int ActiveEmployeeCount,
    int PresentEmployeeDays,
    decimal AttendanceRatePercent);

public record GetAttendanceSummaryQuery(int Year, int Month) : IRequest<AttendanceSummaryDto>;
