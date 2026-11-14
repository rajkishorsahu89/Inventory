using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.MergeConversations;

public class MergeConversationsCommandHandler : IRequestHandler<MergeConversationsCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantContext _tenant;

    public MergeConversationsCommandHandler(
        IConversationRepository repo, IUnitOfWork uow, ITenantContext tenant)
    {
        _repo = repo;
        _uow = uow;
        _tenant = tenant;
    }

    public async Task Handle(MergeConversationsCommand request, CancellationToken cancellationToken)
    {
        var source = await _repo.GetByIdAsync(request.SourceId, cancellationToken)
            ?? throw new InvalidOperationException("Source conversation not found.");
        var target = await _repo.GetByIdAsync(request.TargetId, cancellationToken)
            ?? throw new InvalidOperationException("Target conversation not found.");

        if (source.TenantId != _tenant.TenantId || target.TenantId != _tenant.TenantId)
            throw new UnauthorizedAccessException();

        if (source.Status != ConversationStatus.Closed)
            source.Close();

        var note = target.AddNote(
            $"Merged from conversation with {source.ContactName} ({source.Channel}, #{source.ExternalId})",
            request.AgentName);
        _repo.AddMessage(note);

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
