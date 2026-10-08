namespace ERP.Modules.Crm.Application.Conversations;

public interface IConversationReadService
{
    Task<IReadOnlyList<ConversationDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ConversationDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
