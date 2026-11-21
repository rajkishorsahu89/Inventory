using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Holidays;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RunLeaveCarryForward;

public class RunLeaveCarryForwardCommandHandler : IRequestHandler<RunLeaveCarryForwardCommand>
{
    private readonly ILeaveCarryForwardRecordRepository _repo;
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly ILeavePolicyReadService _leavePolicyReadService;
    private readonly IHolidayReadService _holidayReadService;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _tenantContext;

    public RunLeaveCarryForwardCommandHandler(
        ILeaveCarryForwardRecordRepository repo,
        ILeaveRequestReadService leaveRequestReadService,
        ILeavePolicyReadService leavePolicyReadService,
        IHolidayReadService holidayReadService,
        IUnitOfWork uow,
        ITenantContext tenantContext)
    {
        _repo = repo;
        _leaveRequestReadService = leaveRequestReadService;
        _leavePolicyReadService = leavePolicyReadService;
        _holidayReadService = holidayReadService;
        _uow = uow;
        _tenantContext = tenantContext;
    }

    public async Task Handle(RunLeaveCarryForwardCommand request, CancellationToken cancellationToken)
    {
        if (request.Year < 2000 || request.Year > DateTime.UtcNow.Year + 1)
            throw new DomainException("Invalid carry-forward year.");

        // Idempotent — do not re-run if records already exist for this tenant+year.
        if (await _repo.ExistsForYearAsync(_tenantContext.TenantId, request.Year, cancellationToken))
            throw new DomainException($"Carry-forward for {request.Year} has already been processed.");

        var priorYear = request.Year - 1;
        var priorYearStart = new DateOnly(priorYear, 1, 1);
        var priorYearEnd = new DateOnly(priorYear, 12, 31);

        var policies = await _leavePolicyReadService.GetAll(cancellationToken);
        var activePolicies = policies.Where(p => p.IsActive && p.CarryForwardLimit > 0).ToList();

        if (activePolicies.Count == 0)
            return;

        var holidays = await _holidayReadService.GetDatesBetween(priorYearStart, priorYearEnd, cancellationToken);
        var holidaySet = new HashSet<DateOnly>(holidays);

        var allRequests = await _leaveRequestReadService.GetAll(cancellationToken);
        var allPriorRequests = allRequests.Where(r => r.StartDate.Year == priorYear).ToList();

        var byEmployee = allPriorRequests
            .Where(r => r.Status == "Approved")
            .GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var (employeeId, requests) in byEmployee)
        {
            foreach (var policy in activePolicies)
            {
                var used = requests
                    .Where(r => r.LeaveType == policy.Code)
                    .Sum(r => CountWorkingDays(r.StartDate, r.EndDate, holidaySet));

                var unused = Math.Max(0, policy.AnnualDays - used);
                var carryForward = Math.Min(policy.CarryForwardLimit, unused);

                if (carryForward > 0)
                    _repo.Add(LeaveCarryForwardRecord.Create(
                        _tenantContext.TenantId, employeeId, request.Year, policy.Code, carryForward));
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);
    }

    private static int CountWorkingDays(DateOnly start, DateOnly end, HashSet<DateOnly> holidays)
    {
        var days = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            if (holidays.Contains(d)) continue;
            days++;
        }
        return days;
    }
}
