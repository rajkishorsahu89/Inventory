using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Domain.InboxSettings;

public interface IInboxChannelSettingRepository
{
    Task<InboxChannelSetting?> GetByChannelAsync(Channel channel, CancellationToken ct);
    Task<IReadOnlyList<InboxChannelSetting>> GetAllAsync(CancellationToken ct);
    void Add(InboxChannelSetting setting);
}
