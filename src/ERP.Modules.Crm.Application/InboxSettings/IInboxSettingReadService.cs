using ERP.Modules.Crm.Domain.Conversations;

namespace ERP.Modules.Crm.Application.InboxSettings;

public interface IInboxSettingReadService
{
    Task<IReadOnlyList<InboxSettingDto>> GetAllAsync(CancellationToken ct);
    Task<InboxSettingDto?> GetByChannelAsync(Channel channel, CancellationToken ct);
}
