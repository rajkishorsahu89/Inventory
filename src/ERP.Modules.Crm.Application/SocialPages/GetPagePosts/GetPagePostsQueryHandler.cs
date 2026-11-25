using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Application.WhatsAppTemplates;
using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.GetPagePosts;

public class GetPagePostsQueryHandler : IRequestHandler<GetPagePostsQuery, IReadOnlyList<SocialPostDto>>
{
    private readonly ISocialPageRepository _repo;
    private readonly IMetaGraphClient _meta;

    public GetPagePostsQueryHandler(ISocialPageRepository repo, IMetaGraphClient meta)
    {
        _repo = repo;
        _meta = meta;
    }

    public async Task<IReadOnlyList<SocialPostDto>> Handle(GetPagePostsQuery request, CancellationToken ct)
    {
        var connection = await _repo.GetByIdAsync(request.ConnectionId, ct)
            ?? throw new DomainException("Page connection not found.");

        return connection.SocialNetwork == SocialNetwork.Instagram && connection.InstagramAccountId is not null
            ? await _meta.GetInstagramMediaAsync(connection.InstagramAccountId, connection.PageAccessToken, ct)
            : await _meta.GetFacebookPagePostsAsync(connection.PageId, connection.PageAccessToken, ct);
    }
}
