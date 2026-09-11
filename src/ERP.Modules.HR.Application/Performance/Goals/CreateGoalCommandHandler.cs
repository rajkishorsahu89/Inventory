using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public class CreateGoalCommandHandler : IRequestHandler<CreateGoalCommand, Guid>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IGoalRepository _goalRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateGoalCommandHandler(
        IEmployeeReadService employeeReadService,
        IGoalRepository goalRepository,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _goalRepository = goalRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var goal = Goal.Create(_tenantContext.TenantId, me.Id, request.Title, request.Description, request.DueDate);

        await _goalRepository.Add(goal, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return goal.Id;
    }
}
