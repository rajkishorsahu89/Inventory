namespace ERP.Modules.Crm.Application.Conversations;

public interface IConversationReadService
{
    Task<IReadOnlyList<ConversationDto>> GetAllAsync(string? search, CancellationToken cancellationToken);
    Task<ConversationDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<MessageSearchResultDto>> SearchMessagesAsync(string q, CancellationToken cancellationToken);
}
