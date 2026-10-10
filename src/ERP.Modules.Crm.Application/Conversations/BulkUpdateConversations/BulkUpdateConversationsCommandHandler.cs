using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.BulkUpdateConversations;

public class BulkUpdateConversationsCommandHandler : IRequestHandler<BulkUpdateConversationsCommand, int>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public BulkUpdateConversationsCommandHandler(IConversationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<int> Handle(BulkUpdateConversationsCommand request, CancellationToken ct)
    {
        int updated = 0;

        foreach (var id in request.ConversationIds)
        {
            var conv = await _repo.GetByIdAsync(id, ct);
            if (conv is null) continue;

            try
            {
                switch (request.Action)
                {
                    case "Close":    conv.Close();    break;
                    case "Reopen":   conv.Reopen();   break;
                    case "Pending":  /* status set below */ break;
                    case "Assign" when request.AgentId.HasValue:
                        conv.Assign(request.AgentId.Value, request.AgentName ?? "");
                        break;
                    case "Unassign": conv.Unassign(); break;
                }
                updated++;
            }
            catch { /* skip already-closed or other domain errors */ }
        }

        await _uow.SaveChangesAsync(ct);
        return updated;
    }
}
