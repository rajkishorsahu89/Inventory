using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Sessions;

public class UserSessionService : IUserSessionService
{
    // Matches JwtTokenIssuer's own token lifetime (DateTime.UtcNow.AddHours(1)) so a
    // session row never outlives the token it was created for, or vice versa.
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(1);

    private readonly PlatformDbContext _db;

    public UserSessionService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<UserSession> Create(Guid tenantId, Guid userId, string? userAgent, string? ipAddress, CancellationToken cancellationToken)
    {
        var session = UserSession.Create(tenantId, userId, DeviceLabel.FromUserAgent(userAgent), ipAddress, DateTime.UtcNow.Add(SessionLifetime));
        _db.UserSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task<bool> TouchIfActive(Guid sessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var updated = await _db.UserSessions
            .Where(s => s.Id == sessionId && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.LastSeenAt, now), cancellationToken);
        return updated > 0;
    }

    public async Task<IReadOnlyList<UserSessionDto>> GetActiveForUser(Guid userId, Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return await _db.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastSeenAt)
            .Select(s => new UserSessionDto(s.Id, s.DeviceLabel, s.IpAddress, s.CreatedAt, s.LastSeenAt, s.ExpiresAt, s.Id == currentSessionId))
            .ToListAsync(cancellationToken);
    }

    public async Task Revoke(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await _db.UserSessions.SingleOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, cancellationToken);
        if (session is null) return;

        session.Revoke();
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllOthers(Guid userId, Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await _db.UserSessions
            .Where(s => s.UserId == userId && s.Id != currentSessionId && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAt, now), cancellationToken);
    }
}
