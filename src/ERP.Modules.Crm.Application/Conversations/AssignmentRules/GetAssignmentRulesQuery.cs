using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignmentRules;

public record GetAssignmentRulesQuery : IRequest<IReadOnlyList<AssignmentRuleDto>>;

public class GetAssignmentRulesQueryHandler : IRequestHandler<GetAssignmentRulesQuery, IReadOnlyList<AssignmentRuleDto>>
{
    private readonly IAssignmentRuleRepository _repo;
    public GetAssignmentRulesQueryHandler(IAssignmentRuleRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<AssignmentRuleDto>> Handle(GetAssignmentRulesQuery _, CancellationToken ct)
    {
        var rules = await _repo.GetAllAsync(ct);
        return rules.Select(ToDto).ToList();
    }

    internal static AssignmentRuleDto ToDto(AssignmentRule r) => new(
        r.Id, r.Channel, r.Strategy.ToString(), r.Priority, r.IsActive,
        r.DirectAgentId, r.DirectAgentName,
        r.AgentPool.Select(a => new AssignmentRuleAgentDto(a.AgentId, a.AgentName)).ToList());
}
