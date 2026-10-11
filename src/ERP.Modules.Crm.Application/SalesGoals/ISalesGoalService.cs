using ERP.Modules.Crm.Domain.SalesGoals;

namespace ERP.Modules.Crm.Application.SalesGoals;

public record SalesGoalDto(
    Guid Id,
    Guid? UserId,
    string Period,
    string PeriodKey,
    decimal TargetAmount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public interface ISalesGoalService
{
    Task<IReadOnlyList<SalesGoalDto>> GetAll(CancellationToken ct);
    Task<SalesGoalDto?> GetById(Guid id, CancellationToken ct);
    Task<Guid> Create(Guid tenantId, Guid? userId, GoalPeriod period, string periodKey, decimal targetAmount, CancellationToken ct);
    Task Update(Guid id, decimal targetAmount, CancellationToken ct);
    Task Delete(Guid id, CancellationToken ct);
}
