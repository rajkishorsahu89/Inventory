using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Conversations;

public enum AssignmentStrategy { Direct, RoundRobin }

public record AssignmentRuleAgent(Guid AgentId, string AgentName);

public class AssignmentRule : Entity
{
    // null = matches any channel
    public string? Channel { get; private set; }
    public AssignmentStrategy Strategy { get; private set; }
    public int Priority { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }

    // Direct strategy
    public Guid? DirectAgentId { get; private set; }
    public string? DirectAgentName { get; private set; }

    // RoundRobin strategy — EF serialises to JSON
    private List<AssignmentRuleAgent> _agentPool = new();
    public IReadOnlyList<AssignmentRuleAgent> AgentPool => _agentPool;
    public int RoundRobinIndex { get; private set; }

    private AssignmentRule() { }

    public static AssignmentRule CreateDirect(
        Guid tenantId, string? channel,
        Guid agentId, string agentName, int priority)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Channel = channel, Strategy = AssignmentStrategy.Direct,
            DirectAgentId = agentId, DirectAgentName = agentName,
            Priority = priority, CreatedAt = DateTime.UtcNow,
        };

    public static AssignmentRule CreateRoundRobin(
        Guid tenantId, string? channel,
        IEnumerable<AssignmentRuleAgent> pool, int priority)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Channel = channel, Strategy = AssignmentStrategy.RoundRobin,
            _agentPool = pool.ToList(),
            Priority = priority, CreatedAt = DateTime.UtcNow,
        };

    public void Update(string? channel, int priority, bool isActive,
        Guid? directAgentId, string? directAgentName,
        IEnumerable<AssignmentRuleAgent>? pool)
    {
        Channel = channel;
        Priority = priority;
        IsActive = isActive;
        DirectAgentId = directAgentId;
        DirectAgentName = directAgentName;
        if (pool is not null) _agentPool = pool.ToList();
    }

    // Returns (agentId, agentName) if this rule applies to the given channel, null otherwise.
    public (Guid AgentId, string AgentName)? TryAssign(string incomingChannel)
    {
        if (!IsActive) return null;
        if (Channel is not null && Channel != incomingChannel) return null;

        return Strategy switch
        {
            AssignmentStrategy.Direct when DirectAgentId.HasValue
                => (DirectAgentId.Value, DirectAgentName!),

            AssignmentStrategy.RoundRobin when _agentPool.Count > 0
                => PickRoundRobin(),

            _ => null,
        };
    }

    private (Guid, string) PickRoundRobin()
    {
        var idx = RoundRobinIndex % _agentPool.Count;
        RoundRobinIndex = (idx + 1) % _agentPool.Count;
        return (_agentPool[idx].AgentId, _agentPool[idx].AgentName);
    }
}
