using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Sessions;

public class PlatformStaffSessionService : IPlatformStaffSessionService
{
    // Matches JwtTokenIssuer's own token lifetime (DateTime.UtcNow.AddHours(1)),
    // same reasoning as UserSessionService.SessionLifetime.
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(1);

    private readonly PlatformDbContext _db;

    public PlatformStaffSessionService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<PlatformStaffSession> Create(Guid staffUserId, string? userAgent, string? ipAddress, CancellationToken cancellationToken)
    {
        var session = PlatformStaffSession.Create(staffUserId, DeviceLabel.FromUserAgent(userAgent), ipAddress, DateTime.UtcNow.Add(SessionLifetime));
        _db.PlatformStaffSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task<bool> TouchIfActive(Guid sessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var updated = await _db.PlatformStaffSessions
            .Where(s => s.Id == sessionId && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.LastSeenAt, now), cancellationToken);
        return updated > 0;
    }

    public async Task<IReadOnlyList<PlatformStaffSessionDto>> GetActiveForStaff(Guid staffUserId, Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return await _db.PlatformStaffSessions
            .AsNoTracking()
            .Where(s => s.StaffUserId == staffUserId && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastSeenAt)
            .Select(s => new PlatformStaffSessionDto(s.Id, s.DeviceLabel, s.IpAddress, s.CreatedAt, s.LastSeenAt, s.ExpiresAt, s.Id == currentSessionId))
            .ToListAsync(cancellationToken);
    }

    public async Task Revoke(Guid staffUserId, Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await _db.PlatformStaffSessions.SingleOrDefaultAsync(s => s.Id == sessionId && s.StaffUserId == staffUserId, cancellationToken);
        if (session is null) return;

        session.Revoke();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllOthers(Guid staffUserId, Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await _db.PlatformStaffSessions
            .Where(s => s.StaffUserId == staffUserId && s.Id != currentSessionId && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAt, now), cancellationToken);
    }
}
