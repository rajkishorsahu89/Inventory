using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Domain.InboxSettings;

public interface IInboxChannelSettingRepository
{
    Task<InboxChannelSetting?> GetByChannelAsync(Channel channel, CancellationToken ct);
    /// <summary>Bypasses tenant filter — use only in unauthenticated webhook handlers.</summary>
    Task<InboxChannelSetting?> GetByChannelForWebhookAsync(Channel channel, CancellationToken ct);
    Task<IReadOnlyList<InboxChannelSetting>> GetAllAsync(CancellationToken ct);
    void Add(InboxChannelSetting setting);
}
