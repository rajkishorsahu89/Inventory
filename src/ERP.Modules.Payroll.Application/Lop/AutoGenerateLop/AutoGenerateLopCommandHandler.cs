using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Attendance.GetAttendanceForEmployee;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.Payroll.Domain.Lop;
using ERP.Platform.Organisations;
using MediatR;

namespace ERP.Modules.Payroll.Application.Lop.AutoGenerateLop;

public class AutoGenerateLopCommandHandler : IRequestHandler<AutoGenerateLopCommand, IReadOnlyList<LopGenerationResultDto>>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IAttendanceReadService _attendanceReadService;
    private readonly ILeaveRequestReadService _leaveRequestReadService;
    private readonly ILopEntryRepository _lopEntryRepository;
    private readonly IOrganisationWorkScheduleService _workScheduleService;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AutoGenerateLopCommandHandler(
        IEmployeeReadService employeeReadService,
        IAttendanceReadService attendanceReadService,
        ILeaveRequestReadService leaveRequestReadService,
        ILopEntryRepository lopEntryRepository,
        IOrganisationWorkScheduleService workScheduleService,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _attendanceReadService = attendanceReadService;
        _leaveRequestReadService = leaveRequestReadService;
        _lopEntryRepository = lopEntryRepository;
        _workScheduleService = workScheduleService;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<LopGenerationResultDto>> Handle(AutoGenerateLopCommand request, CancellationToken cancellationToken)
    {
        var orgId = _tenantContext.TenantId;
        var schedule = await _workScheduleService.Get(orgId, cancellationToken);
        var workingDays = new HashSet<DayOfWeek>(schedule.WorkingDays.Select(d => (DayOfWeek)d));

        // Build set of all working dates in the target month.
        var monthStart = new DateOnly(request.Year, request.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // Only process days up to and including yesterday — today's attendance isn't complete.
        var cutoff = today.AddDays(-1) < monthEnd ? today.AddDays(-1) : monthEnd;

        var allWorkingDates = new List<DateOnly>();
        for (var d = monthStart; d <= cutoff; d = d.AddDays(1))
        {
            if (workingDays.Contains(d.DayOfWeek))
                allWorkingDates.Add(d);
        }

        if (allWorkingDates.Count == 0)
            return [];

        var employees = await _employeeReadService.GetAll(cancellationToken);
        var activeEmployees = employees.Where(e => e.Status == "Active").ToList();

        var results = new List<LopGenerationResultDto>();

        foreach (var emp in activeEmployees)
        {
            // Skip employees who joined after the month ended or were not yet active.
            if (emp.DateOfJoining > monthEnd)
                continue;

            var joinCutoff = emp.DateOfJoining > monthStart ? emp.DateOfJoining : monthStart;

            var attendance = await _attendanceReadService.GetForEmployee(emp.Id, cancellationToken);
            var presentDates = attendance
                .Where(a => a.Date >= joinCutoff && a.Date <= cutoff)
                .Select(a => a.Date)
                .ToHashSet();

            var leaveRequests = await _leaveRequestReadService.GetForEmployee(emp.Id, cancellationToken);
            // Expand approved leave into individual covered dates.
            var leaveCoveredDates = new HashSet<DateOnly>();
            foreach (var lr in leaveRequests.Where(l => l.Status == "Approved" && l.StartDate <= cutoff && l.EndDate >= joinCutoff))
            {
                for (var d = lr.StartDate > joinCutoff ? lr.StartDate : joinCutoff; d <= lr.EndDate && d <= cutoff; d = d.AddDays(1))
                    leaveCoveredDates.Add(d);
            }

            var eligibleDates = allWorkingDates.Where(d => d >= joinCutoff).ToList();
            decimal absentDays = eligibleDates.Count(d => !presentDates.Contains(d) && !leaveCoveredDates.Contains(d));

            if (absentDays <= 0)
            {
                results.Add(new LopGenerationResultDto(emp.Id, $"{emp.FirstName} {emp.LastName}", 0, false));
                continue;
            }

            var existing = (await _lopEntryRepository.GetByPeriod(request.Month, request.Year, cancellationToken))
                .FirstOrDefault(l => l.EmployeeId == emp.Id);

            if (existing is not null)
            {
                existing.Update(absentDays, "Auto-generated from attendance");
            }
            else
            {
                var entry = LopEntry.Create(orgId, emp.Id, request.Month, request.Year, absentDays, "Auto-generated from attendance");
                await _lopEntryRepository.Add(entry, cancellationToken);
            }

            results.Add(new LopGenerationResultDto(emp.Id, $"{emp.FirstName} {emp.LastName}", absentDays, true));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return results;
    }
}
