using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveBalance;

public class GetLeaveBalanceQueryHandler : IRequestHandler<GetLeaveBalanceQuery, IReadOnlyList<LeaveBalanceDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly IHolidayReadService _holidayReadService;

    public GetLeaveBalanceQueryHandler(ILeaveRequestReadService leaveRequestReadService, IHolidayReadService holidayReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
        _holidayReadService = holidayReadService;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(request.Year, 1, 1);
        var yearEnd = new DateOnly(request.Year, 12, 31);

        var holidays = await _holidayReadService.GetDatesBetween(yearStart, yearEnd, cancellationToken);
        var allRequests = await _leaveRequestReadService.GetForEmployee(request.EmployeeId, cancellationToken);

        var approvedThisYear = allRequests.Where(r => r.Status == "Approved" && r.StartDate.Year == request.Year);

        return LeaveEntitlements.AnnualDays
            .Select(entry =>
            {
                var usedDays = approvedThisYear
                    .Where(r => r.LeaveType == entry.Key.ToString())
                    .Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays));

                return new LeaveBalanceDto(entry.Key.ToString(), entry.Value, usedDays, entry.Value - usedDays);
            })
            .ToList();
    }
}
