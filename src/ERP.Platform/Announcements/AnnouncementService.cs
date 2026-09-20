using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Announcements;

public class AnnouncementService : IAnnouncementService
{
    private readonly PlatformDbContext _db;

    public AnnouncementService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> Publish(
        Guid tenantId, string title, string body, Guid publishedByUserId, DateOnly? expiresOn, CancellationToken cancellationToken)
    {
        var announcement = Announcement.Publish(tenantId, title, body, publishedByUserId, expiresOn);
        _db.Announcements.Add(announcement);
        await _db.SaveChangesAsync(cancellationToken);
        return announcement.Id;
    }

    public Task<IReadOnlyList<AnnouncementDto>> GetActive(Guid tenantId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.Date);
        return Project(_db.Announcements.Where(a => a.TenantId == tenantId && (a.ExpiresOn == null || a.ExpiresOn >= today)), cancellationToken);
    }

    public Task<IReadOnlyList<AnnouncementDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
        => Project(_db.Announcements.Where(a => a.TenantId == tenantId), cancellationToken);

    public async Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var announcement = await _db.Announcements.SingleOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken);
        if (announcement is null) return;

        _db.Announcements.Remove(announcement);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<AnnouncementDto>> Project(IQueryable<Announcement> query, CancellationToken cancellationToken)
        => await query
            .AsNoTracking()
            .OrderByDescending(a => a.PublishedAt)
            .Select(a => new AnnouncementDto(a.Id, a.Title, a.Body, a.PublishedByUserId, a.PublishedAt, a.ExpiresOn))
            .ToListAsync(cancellationToken);
}
