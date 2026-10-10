namespace ERP.Modules.Crm.Domain.Conversations;

public interface IAssignmentRuleRepository
{
    Task<IReadOnlyList<AssignmentRule>> GetAllAsync(CancellationToken cancellationToken);
    Task<AssignmentRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    void Add(AssignmentRule rule);
    void Remove(AssignmentRule rule);
}
