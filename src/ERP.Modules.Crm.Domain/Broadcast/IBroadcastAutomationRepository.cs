namespace ERP.Modules.Crm.Domain.Broadcast;

public interface IBroadcastAutomationRepository
{
    Task<IReadOnlyList<BroadcastAutomation>> GetAllAsync(CancellationToken ct);
    Task<IReadOnlyList<BroadcastAutomation>> GetActiveByTriggerAsync(AutomationTriggerEvent trigger, CancellationToken ct);
    Task<BroadcastAutomation?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(BroadcastAutomation automation, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
