using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.LinkConversation;

public class LinkConversationCommandHandler : IRequestHandler<LinkConversationCommand>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IUnitOfWork _uow;

    public LinkConversationCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo,
        IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task Handle(LinkConversationCommand request, CancellationToken cancellationToken)
    {
        var conv = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        if (request.ContactId.HasValue) conv.LinkContact(request.ContactId.Value);
        if (request.LeadId.HasValue) conv.LinkLead(request.LeadId.Value);

        await _uow.SaveChangesAsync(cancellationToken);
    }
}
