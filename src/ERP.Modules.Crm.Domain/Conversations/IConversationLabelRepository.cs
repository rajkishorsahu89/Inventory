namespace ERP.Modules.Crm.Domain.Conversations;

public interface IConversationLabelRepository
{
    Task<IReadOnlyList<ConversationLabel>> GetAllAsync(CancellationToken cancellationToken);
    Task<ConversationLabel?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    void Add(ConversationLabel label);
    void Remove(ConversationLabel label);
}
