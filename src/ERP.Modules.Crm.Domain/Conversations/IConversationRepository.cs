namespace ERP.Modules.Crm.Domain.Conversations;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Conversation?> GetByExternalIdAsync(Channel channel, string externalId, CancellationToken cancellationToken);
    Task<ConversationMessage?> GetMessageByExternalIdAsync(string externalMessageId, CancellationToken cancellationToken);
    void Add(Conversation conversation);
    void AddMessage(ConversationMessage message);
    void Remove(Conversation conversation);
}
