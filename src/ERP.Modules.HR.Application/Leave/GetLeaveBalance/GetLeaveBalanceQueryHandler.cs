using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveBalance;

public class GetLeaveBalanceQueryHandler : IRequestHandler<GetLeaveBalanceQuery, IReadOnlyList<LeaveBalanceDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly IHolidayReadService _holidayReadService;
    private readonly ILeavePolicyReadService _leavePolicyReadService;

    public GetLeaveBalanceQueryHandler(
        ILeaveRequestReadService leaveRequestReadService, IHolidayReadService holidayReadService, ILeavePolicyReadService leavePolicyReadService)
    {
        _leaveRequestReadService = leaveRequestReadService;
        _holidayReadService = holidayReadService;
        _leavePolicyReadService = leavePolicyReadService;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(request.Year, 1, 1);
        var yearEnd = new DateOnly(request.Year, 12, 31);

        var holidays = await _holidayReadService.GetDatesBetween(yearStart, yearEnd, cancellationToken);
        var allRequests = await _leaveRequestReadService.GetForEmployee(request.EmployeeId, cancellationToken);
        var policies = await _leavePolicyReadService.GetAll(cancellationToken);

        var approvedThisYear = allRequests.Where(r => r.Status == "Approved" && r.StartDate.Year == request.Year);

        return policies
            .Where(p => p.IsActive)
            .Select(policy =>
            {
                var usedDays = approvedThisYear
                    .Where(r => r.LeaveType == policy.Code)
                    .Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays));

                return new LeaveBalanceDto(policy.Code, policy.AnnualDays, usedDays, policy.AnnualDays - usedDays);
            })
            .ToList();
    }
}
