using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Notifications;

public class NotificationService : INotificationService
{
    private readonly PlatformDbContext _db;
    private readonly INotificationPusher? _pusher;

    public NotificationService(PlatformDbContext db, INotificationPusher? pusher = null)
    {
        _db = db;
        _pusher = pusher;
    }

    public async Task Create(
        Guid tenantId, Guid userId, string title, string body, string? link, NotificationCategory category,
        CancellationToken cancellationToken, NotificationAction[]? actions = null)
    {
        var muted = await _db.NotificationPreferences
            .AnyAsync(p => p.UserId == userId && p.Category == category, cancellationToken);
        if (muted) return;

        var notification = Notification.Create(tenantId, userId, title, body, link, category, actions);
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(cancellationToken);

        if (_pusher is not null)
        {
            var dto = new NotificationDto(notification.Id, notification.Title, notification.Body, notification.Link, notification.IsRead, notification.CreatedAt, notification.Category.ToString(), notification.GetActions());
            await _pusher.PushAsync(userId, dto, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<NotificationDto>> GetRecent(Guid userId, int take, CancellationToken cancellationToken, IReadOnlySet<NotificationCategory>? excludedCategories = null)
    {
        var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        if (excludedCategories?.Count > 0)
            query = query.Where(n => !excludedCategories.Contains(n.Category));
        var rows = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
        return rows.Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAt, n.Category.ToString(), n.GetActions())).ToList();
    }

    public Task<int> GetUnreadCount(Guid userId, CancellationToken cancellationToken)
        => _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

    public async Task MarkRead(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var notification = await _db.Notifications.SingleOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);
        if (notification is null) return;

        notification.MarkRead();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllRead(Guid userId, CancellationToken cancellationToken)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true), cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferences(Guid userId, CancellationToken cancellationToken)
    {
        var muted = await _db.NotificationPreferences
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.Category)
            .ToListAsync(cancellationToken);

        return Enum.GetValues<NotificationCategory>()
            .Where(c => c != NotificationCategory.Uncategorized)
            .Select(c => new NotificationPreferenceDto(c.ToString(), !muted.Contains(c)))
            .ToList();
    }

    public async Task ClearActionsByUrlFragment(string urlFragment, CancellationToken cancellationToken)
    {
        await _db.Notifications
            .Where(n => n.ActionsJson != null && n.ActionsJson.Contains(urlFragment))
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ActionsJson, (string?)null), cancellationToken);
    }

    public async Task SetPreference(Guid tenantId, Guid userId, NotificationCategory category, bool enabled, CancellationToken cancellationToken)
    {
        var existing = await _db.NotificationPreferences
            .SingleOrDefaultAsync(p => p.UserId == userId && p.Category == category, cancellationToken);

        if (enabled && existing is not null)
        {
            _db.NotificationPreferences.Remove(existing);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else if (!enabled && existing is null)
        {
            _db.NotificationPreferences.Add(NotificationPreference.Mute(tenantId, userId, category));
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
