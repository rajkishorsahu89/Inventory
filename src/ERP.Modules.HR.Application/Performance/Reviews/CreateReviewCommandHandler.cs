using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

// Manager-only — the same ownership shape as Team.ApproveTeamLeaveCommandHandler:
// the target employee's ManagerId must equal the caller's own Employee.Id, checked
// here rather than trusting the client to only ever request reviews for its own
// reports.
public class CreateReviewCommandHandler : IRequestHandler<CreateReviewCommand, Guid>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IPerformanceReviewRepository _reviewRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateReviewCommandHandler(
        IEmployeeReadService employeeReadService,
        IPerformanceReviewRepository reviewRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _reviewRepository = reviewRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var employee = await _employeeReadService.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (employee.ManagerId != me.Id)
            throw new DomainException("You are not this employee's manager.");

        var review = PerformanceReview.Create(_tenantContext.TenantId, request.EmployeeId, me.Id, request.PeriodStart, request.PeriodEnd);

        await _reviewRepository.Add(review, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return review.Id;
    }
}
