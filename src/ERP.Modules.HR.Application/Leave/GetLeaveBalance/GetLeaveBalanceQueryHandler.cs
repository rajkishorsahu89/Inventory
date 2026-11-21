using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.GetLeaveBalance;

public class GetLeaveBalanceQueryHandler : IRequestHandler<GetLeaveBalanceQuery, IReadOnlyList<LeaveBalanceDto>>
{
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly IHolidayReadService _holidayReadService;
    private readonly ILeavePolicyReadService _leavePolicyReadService;
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IOrganisationWorkScheduleService _workScheduleService;
    private readonly ILeaveCarryForwardRecordRepository _carryForwardRepo;
    private readonly ITenantContext _tenantContext;

    public GetLeaveBalanceQueryHandler(
        ILeaveRequestReadService leaveRequestReadService, IHolidayReadService holidayReadService,
        ILeavePolicyReadService leavePolicyReadService, IEmployeeReadService employeeReadService,
        IOrganisationWorkScheduleService workScheduleService,
        ILeaveCarryForwardRecordRepository carryForwardRepo, ITenantContext tenantContext)
    {
        _leaveRequestReadService = leaveRequestReadService;
        _holidayReadService = holidayReadService;
        _leavePolicyReadService = leavePolicyReadService;
        _employeeReadService = employeeReadService;
        _workScheduleService = workScheduleService;
        _carryForwardRepo = carryForwardRepo;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<LeaveBalanceDto>> Handle(GetLeaveBalanceQuery request, CancellationToken cancellationToken)
    {
        var priorYearStart = new DateOnly(request.Year - 1, 1, 1);
        var yearEnd = new DateOnly(request.Year, 12, 31);

        // Spans both years in one call — CountChargeableDays only looks up the
        // dates within whichever request's own start/end it's given, so handing it
        // a superset covering last year too is harmless.
        var holidays = await _holidayReadService.GetDatesBetween(priorYearStart, yearEnd, cancellationToken);
        var schedule = await _workScheduleService.Get(_tenantContext.TenantId, cancellationToken);
        var workingDays = new HashSet<DayOfWeek>(schedule.WorkingDays.Select(d => (DayOfWeek)d));
        var allRequests = await _leaveRequestReadService.GetForEmployee(request.EmployeeId, cancellationToken);
        var policies = await _leavePolicyReadService.GetAll(cancellationToken);
        var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken);

        // Only an employee who was already on the books for the whole prior year can
        // carry anything in — otherwise a new joiner's "prior year" would show zero
        // usage against a full year's entitlement they never actually had, handing
        // them a phantom carry-forward credit for a year they didn't work.
        var eligibleForCarryForward = employee is not null && employee.DateOfJoining <= priorYearStart;

        // Pro-rate the annual entitlement for employees who joined mid-year. Count
        // remaining months (inclusive) from join month to December. Full-year employees
        // and employees who joined before this year get the full entitlement.
        var yearStart = new DateOnly(request.Year, 1, 1);
        var joinedMidYear = employee is not null && employee.DateOfJoining > yearStart;
        var proRateFactor = joinedMidYear
            ? (13 - employee!.DateOfJoining.Month) / 12.0
            : 1.0;

        var approvedThisYear = allRequests.Where(r => r.Status == "Approved" && r.StartDate.Year == request.Year);
        var approvedPriorYear = allRequests.Where(r => r.Status == "Approved" && r.StartDate.Year == request.Year - 1);

        // Prefer materialised carry-forward (locked in by year-end worker) over dynamic computation.
        // If the worker has not yet run for this year, fall back to live calculation.
        var storedRecords = await _carryForwardRepo.GetForEmployeeAsync(request.EmployeeId, request.Year, cancellationToken);
        var storedByType = storedRecords.ToDictionary(r => r.LeaveType, r => r.CarriedForwardDays);

        return policies
            .Where(p => p.IsActive)
            .Select(policy =>
            {
                // Round down to whole days — a partial day is not granted.
                var entitlement = (int)Math.Floor(policy.AnnualDays * proRateFactor);

                var usedDays = approvedThisYear
                    .Where(r => r.LeaveType == policy.Code)
                    .Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays, workingDays));

                int carriedForward;
                if (storedByType.TryGetValue(policy.Code, out var stored))
                {
                    // Use locked-in carry-forward from the year-end worker run.
                    carriedForward = stored;
                }
                else if (eligibleForCarryForward && policy.CarryForwardLimit > 0)
                {
                    var usedPriorYear = approvedPriorYear
                        .Where(r => r.LeaveType == policy.Code)
                        .Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays, workingDays));
                    var priorYearRemaining = Math.Max(0, policy.AnnualDays - usedPriorYear);
                    carriedForward = Math.Min(policy.CarryForwardLimit, priorYearRemaining);
                }
                else
                {
                    carriedForward = 0;
                }

                return new LeaveBalanceDto(policy.Code, entitlement, carriedForward, usedDays, entitlement + carriedForward - usedDays);
            })
            .ToList();
    }
}
