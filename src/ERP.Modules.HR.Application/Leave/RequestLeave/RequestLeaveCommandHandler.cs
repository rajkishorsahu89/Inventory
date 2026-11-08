using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Domain.Holidays;
using ERP.Modules.HR.Domain.Leave;
using ERP.Platform.Notifications;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RequestLeave;

public class RequestLeaveCommandHandler : IRequestHandler<RequestLeaveCommand, Guid>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeavePolicyReadService _leavePolicyReadService;
    private readonly IOrganisationWorkScheduleService _workScheduleService;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notifications;
    private readonly IEmployeeReadService _employeeReadService;

    public RequestLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IHolidayRepository holidayRepository,
        ILeavePolicyReadService leavePolicyReadService,
        IOrganisationWorkScheduleService workScheduleService,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        INotificationService notifications,
        IEmployeeReadService employeeReadService)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _holidayRepository = holidayRepository;
        _leavePolicyReadService = leavePolicyReadService;
        _workScheduleService = workScheduleService;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _employeeReadService = employeeReadService;
    }

    public async Task<Guid> Handle(RequestLeaveCommand request, CancellationToken cancellationToken)
    {
        if (await _leaveRequestRepository.HasOverlapping(request.EmployeeId, request.StartDate, request.EndDate, cancellationToken))
            throw new DomainException("This overlaps with an existing pending or approved leave request.");

        // Leave "year" is the calendar year of the start date — a request spanning
        // New Year's is charged entirely against the year it starts in, kept simple
        // rather than splitting one request across two years' balances.
        var year = request.StartDate.Year;
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);
        var holidays = await _holidayRepository.GetDatesBetween(yearStart, yearEnd, cancellationToken);

        var schedule = await _workScheduleService.Get(_tenantContext.TenantId, cancellationToken);
        var workingDays = new HashSet<DayOfWeek>(schedule.WorkingDays.Select(d => (DayOfWeek)d));

        var requestedDays = LeaveDayCalculator.CountChargeableDays(request.StartDate, request.EndDate, holidays, workingDays);

        var approvedThisYear = await _leaveRequestRepository.GetApprovedForEmployeeInYear(
            request.EmployeeId, request.LeaveType, year, cancellationToken);
        var usedDays = approvedThisYear.Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays, workingDays));

        var policies = await _leavePolicyReadService.GetAll(cancellationToken);
        var policy = policies.SingleOrDefault(p => p.Code == request.LeaveType && p.IsActive)
            ?? throw new DomainException($"\"{request.LeaveType}\" is not a configured leave type.");

        // Pro-rate for mid-year joiners — same formula as GetLeaveBalanceQueryHandler.
        var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken);
        var entitlement = employee is not null && employee.DateOfJoining > yearStart
            ? (int)Math.Floor(policy.AnnualDays * ((13 - employee.DateOfJoining.Month) / 12.0))
            : policy.AnnualDays;

        if (usedDays + requestedDays > entitlement)
        {
            throw new DomainException(
                $"This request needs {requestedDays} day(s) of {request.LeaveType} leave, but only {entitlement - usedDays} remain out of {entitlement} for {year}.");
        }

        var leaveRequest = LeaveRequest.Request(
            _tenantContext.TenantId,
            request.EmployeeId,
            request.LeaveType,
            request.StartDate,
            request.EndDate,
            request.Reason);

        await _leaveRequestRepository.Add(leaveRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Notify the reporting manager — best-effort
        if (employee?.ManagerId is not null)
        {
            var managerUserId = await _employeeReadService.GetUserId(employee.ManagerId.Value, cancellationToken);
            if (managerUserId is not null)
            {
                var days = request.StartDate == request.EndDate
                    ? request.StartDate.ToString("d MMM")
                    : $"{request.StartDate:d MMM} – {request.EndDate:d MMM}";

                await _notifications.Create(
                    _tenantContext.TenantId,
                    managerUserId.Value,
                    "New leave request",
                    $"{employee.FirstName} {employee.LastName} has requested {request.LeaveType} leave ({days}).",
                    "/hr/approvals",
                    NotificationCategory.LeaveDecision,
                    cancellationToken);
            }
        }

        return leaveRequest.Id;
    }
}
