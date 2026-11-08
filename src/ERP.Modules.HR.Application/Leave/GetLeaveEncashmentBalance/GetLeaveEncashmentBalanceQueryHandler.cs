using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveEncashmentBalance;

public class GetLeaveEncashmentBalanceQueryHandler
    : IRequestHandler<GetLeaveEncashmentBalanceQuery, IReadOnlyList<LeaveEncashmentBalanceDto>>
{
    // Only "Earned" leave is eligible for encashment by convention (payroll
    // integration compares against this code — see LeavePolicy.cs).
    private const string EncashableLeaveCode = "Earned";

    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly IHolidayReadService _holidayReadService;
    private readonly ILeavePolicyReadService _leavePolicyReadService;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IOrganisationWorkScheduleService _workScheduleService;
    private readonly ITenantContext _tenantContext;

    public GetLeaveEncashmentBalanceQueryHandler(
        ILeaveRequestReadService leaveRequestReadService,
        IHolidayReadService holidayReadService,
        ILeavePolicyReadService leavePolicyReadService,
        IEmployeeReadService employeeReadService,
        IOrganisationWorkScheduleService workScheduleService,
        ITenantContext tenantContext)
    {
        _leaveRequestReadService = leaveRequestReadService;
        _holidayReadService = holidayReadService;
        _leavePolicyReadService = leavePolicyReadService;
        _employeeReadService = employeeReadService;
        _workScheduleService = workScheduleService;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<LeaveEncashmentBalanceDto>> Handle(
        GetLeaveEncashmentBalanceQuery request, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(request.Year, 1, 1);
        var yearEnd = new DateOnly(request.Year, 12, 31);

        var holidays = await _holidayReadService.GetDatesBetween(yearStart, yearEnd, cancellationToken);
        var schedule = await _workScheduleService.Get(_tenantContext.TenantId, cancellationToken);
        var workingDays = new HashSet<DayOfWeek>(schedule.WorkingDays.Select(d => (DayOfWeek)d));
        var allRequests = await _leaveRequestReadService.GetForEmployee(request.EmployeeId, cancellationToken);
        var policies = await _leavePolicyReadService.GetAll(cancellationToken);

        var approvedThisYear = allRequests
            .Where(r => r.Status == "Approved" && r.StartDate.Year == request.Year)
            .ToList();

        return policies
            .Where(p => p.IsActive && p.Code == EncashableLeaveCode)
            .Select(policy =>
            {
                var used = approvedThisYear
                    .Where(r => r.LeaveType == policy.Code)
                    .Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays, workingDays));

                var remaining = Math.Max(0, policy.AnnualDays - used);

                return new LeaveEncashmentBalanceDto(
                    policy.Code,
                    RemainingDays: remaining,
                    EligibleDays: remaining,
                    EstimatedAmount: null);
            })
            .ToList();
    }
}
