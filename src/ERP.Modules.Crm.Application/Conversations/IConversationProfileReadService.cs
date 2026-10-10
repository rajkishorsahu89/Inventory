namespace ERP.Modules.Crm.Application.Conversations;

public record ConversationProfileDto(
    string Name,
    string? Email,
    string? Phone,
    string? Company,
    bool IsLead,
    string? LeadStatus,
    string? LeadSource,
    int OpenOpportunities,
    DateTime? LastActivityAt);

public interface IConversationProfileReadService
{
    Task<ConversationProfileDto?> GetAsync(Guid conversationId, CancellationToken ct);
}
