namespace ERP.Platform.Sessions;

public record PlatformStaffSessionDto(Guid Id, string? DeviceLabel, string? IpAddress, DateTime CreatedAt, DateTime LastSeenAt, DateTime ExpiresAt, bool IsCurrent);

public interface IPlatformStaffSessionService
{
    Task<PlatformStaffSession> Create(Guid staffUserId, string? userAgent, string? ipAddress, CancellationToken cancellationToken);

    // Single round trip, same reasoning as IUserSessionService.TouchIfActive.
    Task<bool> TouchIfActive(Guid sessionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlatformStaffSessionDto>> GetActiveForStaff(Guid staffUserId, Guid? currentSessionId, CancellationToken cancellationToken);

    // Scoped to staffUserId, not just id — same reasoning as IUserSessionService.Revoke.
    Task Revoke(Guid staffUserId, Guid sessionId, CancellationToken cancellationToken);

    Task RevokeAllOthers(Guid staffUserId, Guid? currentSessionId, CancellationToken cancellationToken);
}
