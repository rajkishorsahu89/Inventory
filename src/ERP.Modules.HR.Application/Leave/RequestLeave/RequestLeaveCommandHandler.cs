using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Domain.Holidays;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.RequestLeave;

public class RequestLeaveCommandHandler : IRequestHandler<RequestLeaveCommand, Guid>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeavePolicyReadService _leavePolicyReadService;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RequestLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IHolidayRepository holidayRepository,
        ILeavePolicyReadService leavePolicyReadService,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _holidayRepository = holidayRepository;
        _leavePolicyReadService = leavePolicyReadService;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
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

        var requestedDays = LeaveDayCalculator.CountChargeableDays(request.StartDate, request.EndDate, holidays);

        var approvedThisYear = await _leaveRequestRepository.GetApprovedForEmployeeInYear(
            request.EmployeeId, request.LeaveType, year, cancellationToken);
        var usedDays = approvedThisYear.Sum(r => LeaveDayCalculator.CountChargeableDays(r.StartDate, r.EndDate, holidays));

        var policies = await _leavePolicyReadService.GetAll(cancellationToken);
        var policy = policies.SingleOrDefault(p => p.Code == request.LeaveType && p.IsActive)
            ?? throw new DomainException($"\"{request.LeaveType}\" is not a configured leave type.");

        var entitlement = policy.AnnualDays;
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

        return leaveRequest.Id;
    }
}
