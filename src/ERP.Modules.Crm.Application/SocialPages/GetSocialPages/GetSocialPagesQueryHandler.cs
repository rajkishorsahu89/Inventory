using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.GetSocialPages;

public class GetSocialPagesQueryHandler : IRequestHandler<GetSocialPagesQuery, IReadOnlyList<SocialPageDto>>
{
    private readonly ISocialPageRepository _repo;

    public GetSocialPagesQueryHandler(ISocialPageRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<SocialPageDto>> Handle(GetSocialPagesQuery request, CancellationToken ct)
    {
        var pages = await _repo.GetAllAsync(ct);
        return pages.Select(p => new SocialPageDto(
            p.Id, p.SocialNetwork.ToString(), p.PageId, p.PageName, p.InstagramAccountId, p.ConnectedAt
        )).ToList();
    }
}
