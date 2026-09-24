using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews.LaunchReviewCycle;

// HR-admin scoped — distinct from CreateReviewCommand, which a manager calls one
// employee at a time for their own report. This is the fan-out: one action creates
// a Draft review for every active employee that doesn't already have one for this
// exact period, with ReviewerId set to the employee's own manager (Employee.ManagerId)
// so the existing manager-owned Submit/Acknowledge flow picks up from there
// unchanged — this only saves each manager from having to remember to click
// "create" once per report at the start of a cycle.
public class LaunchReviewCycleCommandHandler : IRequestHandler<LaunchReviewCycleCommand, LaunchReviewCycleResult>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IPerformanceReviewReadService _reviewReadService;
    private readonly IPerformanceReviewRepository _reviewRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public LaunchReviewCycleCommandHandler(
        IEmployeeReadService employeeReadService,
        IPerformanceReviewReadService reviewReadService,
        IPerformanceReviewRepository reviewRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _reviewReadService = reviewReadService;
        _reviewRepository = reviewRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<LaunchReviewCycleResult> Handle(LaunchReviewCycleCommand request, CancellationToken cancellationToken)
    {
        var activeEmployees = (await _employeeReadService.GetAll(cancellationToken))
            .Where(e => e.Status == "Active")
            .ToList();

        var existingReviews = await _reviewReadService.GetForEmployees(
            activeEmployees.Select(e => e.Id).ToList(), cancellationToken);
        var alreadyCovered = existingReviews
            .Where(r => r.PeriodStart == request.PeriodStart && r.PeriodEnd == request.PeriodEnd)
            .Select(r => r.EmployeeId)
            .ToHashSet();

        var created = 0;
        var skippedNoManager = 0;
        var skippedAlreadyExists = 0;

        foreach (var employee in activeEmployees)
        {
            if (alreadyCovered.Contains(employee.Id))
            {
                skippedAlreadyExists++;
                continue;
            }

            if (employee.ManagerId is null)
            {
                skippedNoManager++;
                continue;
            }

            var review = PerformanceReview.Create(
                _tenantContext.TenantId, employee.Id, employee.ManagerId.Value, request.PeriodStart, request.PeriodEnd);
            await _reviewRepository.Add(review, cancellationToken);
            created++;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LaunchReviewCycleResult(created, skippedNoManager, skippedAlreadyExists);
    }
}
