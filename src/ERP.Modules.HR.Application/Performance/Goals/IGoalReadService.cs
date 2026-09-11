namespace ERP.Modules.HR.Application.Performance.Goals;

public interface IGoalReadService
{
    Task<IReadOnlyList<GoalDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<GoalDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken);
}
