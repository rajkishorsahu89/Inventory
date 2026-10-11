using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.SalesGoals;

public enum GoalPeriod { Monthly, Quarterly }

public class SalesGoal : Entity
{
    public Guid? UserId { get; private set; }
    public GoalPeriod Period { get; private set; }
    public string PeriodKey { get; private set; } = null!; // e.g. "2026-10" or "2026-Q4"
    public decimal TargetAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SalesGoal() { }

    public static SalesGoal Create(Guid tenantId, Guid? userId, GoalPeriod period, string periodKey, decimal targetAmount)
    {
        if (targetAmount <= 0)
            throw new DomainException("Target amount must be positive.");
        if (string.IsNullOrWhiteSpace(periodKey))
            throw new DomainException("Period key is required.");

        return new SalesGoal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Period = period,
            PeriodKey = periodKey.Trim(),
            TargetAmount = targetAmount,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    public void Update(decimal targetAmount)
    {
        if (targetAmount <= 0)
            throw new DomainException("Target amount must be positive.");
        TargetAmount = targetAmount;
        UpdatedAt = DateTime.UtcNow;
    }
}
