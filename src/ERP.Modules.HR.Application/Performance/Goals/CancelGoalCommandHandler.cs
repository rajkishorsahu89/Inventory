using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Employees;
using ERP.Modules.HR.Application.Team;
using ERP.Modules.HR.Domain.Performance;
using MediatR;

namespace ERP.Modules.HR.Application.Performance.Goals;

public class CancelGoalCommandHandler : IRequestHandler<CancelGoalCommand>
{
    private readonly IEmployeeReadService _employeeReadService;
    private readonly IGoalRepository _goalRepository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CancelGoalCommandHandler(
        IEmployeeReadService employeeReadService,
        IGoalRepository goalRepository,
        ICurrentUserContext currentUserContext,
        IUnitOfWork unitOfWork)
    {
        _employeeReadService = employeeReadService;
        _goalRepository = goalRepository;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CancelGoalCommand request, CancellationToken cancellationToken)
    {
        var me = await CurrentManagerResolver.ResolveAsync(_employeeReadService, _currentUserContext.UserId, cancellationToken);

        var goal = await _goalRepository.GetById(request.GoalId, cancellationToken)
            ?? throw new DomainException("Goal not found.");

        if (goal.EmployeeId != me.Id)
            throw new DomainException("You can only cancel your own goals.");

        goal.Cancel();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
