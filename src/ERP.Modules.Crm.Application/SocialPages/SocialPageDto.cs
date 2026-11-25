namespace ERP.Modules.Crm.Application.SocialPages;

public record SocialPageDto(
    Guid Id,
    string SocialNetwork,
    string PageId,
    string PageName,
    string? InstagramAccountId,
    DateTime ConnectedAt);

public record SocialPostDto(
    string Id,
    string Message,
    string? ImageUrl,
    string? Link,
    DateTime CreatedAt,
    int Likes,
    int Comments,
    int Shares,
    int Reach,
    bool IsScheduled,
    DateTime? ScheduledAt);
