using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.CreatePost;

public record CreatePostCommand(
    Guid ConnectionId,
    string Message,
    string? ImageUrl,
    DateTime? ScheduledAt
) : IRequest<string>;
