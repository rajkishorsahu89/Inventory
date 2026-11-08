namespace ERP.Platform.Announcements;

public record AnnouncementDto(Guid Id, string Title, string Body, Guid PublishedByUserId, DateTimeOffset PublishedAt, DateOnly? ExpiresOn);

public interface IAnnouncementService
{
    Task<Guid> Publish(Guid tenantId, string title, string body, Guid publishedByUserId, DateOnly? expiresOn, CancellationToken cancellationToken);

    // Only announcements still current (ExpiresOn is null or in the future) —
    // the ordinary "what should I see today" view every user gets.
    Task<IReadOnlyList<AnnouncementDto>> GetActive(Guid tenantId, CancellationToken cancellationToken);

    // Unfiltered by expiry — the admin management view, so a withdrawn/expired
    // announcement doesn't just disappear from whoever published it.
    Task<IReadOnlyList<AnnouncementDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task Update(Guid tenantId, Guid id, string title, string body, DateOnly? expiresOn, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken);
}
