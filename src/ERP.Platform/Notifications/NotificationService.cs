using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Notifications;

public class NotificationService : INotificationService
{
    private readonly PlatformDbContext _db;

    public NotificationService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task Create(Guid tenantId, Guid userId, string title, string body, string? link, CancellationToken cancellationToken)
    {
        _db.Notifications.Add(Notification.Create(tenantId, userId, title, body, link));
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetRecent(Guid userId, int take, CancellationToken cancellationToken)
        => await _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);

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
}
