using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignmentRules;

public record UpsertAssignmentRuleCommand(
    Guid? Id,
    string? Channel,
    string Strategy,
    int Priority,
    bool IsActive,
    Guid? DirectAgentId,
    string? DirectAgentName,
    IReadOnlyList<AssignmentRuleAgentDto> AgentPool
) : IRequest<AssignmentRuleDto>;

public class UpsertAssignmentRuleCommandHandler : IRequestHandler<UpsertAssignmentRuleCommand, AssignmentRuleDto>
{
    private readonly IAssignmentRuleRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _tenant;

    public UpsertAssignmentRuleCommandHandler(
        IAssignmentRuleRepository repo, IUnitOfWork uow, ITenantContext tenant)
    {
        _repo = repo; _uow = uow; _tenant = tenant;
    }

    public async Task<AssignmentRuleDto> Handle(UpsertAssignmentRuleCommand cmd, CancellationToken ct)
    {
        var strategy = Enum.Parse<AssignmentStrategy>(cmd.Strategy, ignoreCase: true);
        var pool = cmd.AgentPool.Select(a => new AssignmentRuleAgent(a.AgentId, a.AgentName));

        AssignmentRule rule;
        if (cmd.Id.HasValue)
        {
            rule = await _repo.GetByIdAsync(cmd.Id.Value, ct)
                ?? throw new InvalidOperationException($"Assignment rule {cmd.Id} not found.");
            rule.Update(cmd.Channel, cmd.Priority, cmd.IsActive,
                cmd.DirectAgentId, cmd.DirectAgentName, pool);
        }
        else
        {
            rule = strategy == AssignmentStrategy.Direct
                ? AssignmentRule.CreateDirect(_tenant.TenantId, cmd.Channel,
                    cmd.DirectAgentId!.Value, cmd.DirectAgentName!, cmd.Priority)
                : AssignmentRule.CreateRoundRobin(_tenant.TenantId, cmd.Channel, pool, cmd.Priority);
            _repo.Add(rule);
        }

        await _uow.SaveChangesAsync(ct);
        return GetAssignmentRulesQueryHandler.ToDto(rule);
    }
}
