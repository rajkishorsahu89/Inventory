using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.GetPagePosts;

public record GetPagePostsQuery(Guid ConnectionId) : IRequest<IReadOnlyList<SocialPostDto>>;
