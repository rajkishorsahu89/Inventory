using ERP.Modules.Crm.Application.InboxSettings;
using ERP.Modules.Crm.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class InboxSettingReadService : IInboxSettingReadService
{
    private readonly CrmDbContext _db;

    public InboxSettingReadService(CrmDbContext db) => _db = db;

    public async Task<IReadOnlyList<InboxSettingDto>> GetAllAsync(CancellationToken ct)
    {
        var rows = await _db.InboxChannelSettings.AsNoTracking().ToListAsync(ct);
        return rows.Select(Map).ToList();
    }

    public async Task<InboxSettingDto?> GetByChannelAsync(Channel channel, CancellationToken ct)
    {
        var row = await _db.InboxChannelSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Channel == channel, ct);
        return row is null ? null : Map(row);
    }

    private static InboxSettingDto Map(Domain.InboxSettings.InboxChannelSetting s) => new(
        s.Channel.ToString(),
        s.IsEnabled,
        s.AccessToken,
        s.AppSecret,
        s.WebhookVerifyToken,
        s.PhoneNumberId,
        s.WabaId,
        s.PageId,
        s.SmtpHost,
        s.SmtpPort,
        s.SmtpUseSsl,
        s.SmtpUser,
        s.SmtpPassword,
        s.FromAddress,
        s.FromName
    );
}
