namespace ERP.Platform.Sessions;

public record UserSessionDto(Guid Id, string? DeviceLabel, string? IpAddress, DateTime CreatedAt, DateTime LastSeenAt, DateTime ExpiresAt, bool IsCurrent);

public interface IUserSessionService
{
    Task<UserSession> Create(Guid tenantId, Guid userId, string? userAgent, string? ipAddress, CancellationToken cancellationToken);

    // Single round trip: an UPDATE guarded by the same predicate IsActive checks,
    // so the JWT validation event that calls this on every request never needs a
    // separate read before the write. Returns whether the session was (and still
    // is) active.
    Task<bool> TouchIfActive(Guid sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSessionDto>> GetActiveForUser(Guid userId, Guid? currentSessionId, CancellationToken cancellationToken);

    // Scoped to userId, not just id — same reasoning as INotificationService.MarkRead:
    // revoking someone else's session by guessing its id must never succeed.
    Task Revoke(Guid userId, Guid sessionId, CancellationToken cancellationToken);

    Task RevokeAllOthers(Guid userId, Guid? currentSessionId, CancellationToken cancellationToken);
}
