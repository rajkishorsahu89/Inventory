using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.AssignmentRules;

public record DeleteAssignmentRuleCommand(Guid Id) : IRequest;

public class DeleteAssignmentRuleCommandHandler : IRequestHandler<DeleteAssignmentRuleCommand>
{
    private readonly IAssignmentRuleRepository _repo;
    private readonly IUnitOfWork _uow;
    public DeleteAssignmentRuleCommandHandler(IAssignmentRuleRepository repo, IUnitOfWork uow)
        => (_repo, _uow) = (repo, uow);

    public async Task Handle(DeleteAssignmentRuleCommand cmd, CancellationToken ct)
    {
        var rule = await _repo.GetByIdAsync(cmd.Id, ct);
        if (rule is null) return;
        _repo.Remove(rule);
        await _uow.SaveChangesAsync(ct);
    }
}
