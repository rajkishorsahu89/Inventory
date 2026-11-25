using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Application.WhatsAppTemplates;
using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.CreatePost;

public class CreatePostCommandHandler : IRequestHandler<CreatePostCommand, string>
{
    private readonly ISocialPageRepository _repo;
    private readonly IMetaGraphClient _meta;

    public CreatePostCommandHandler(ISocialPageRepository repo, IMetaGraphClient meta)
    {
        _repo = repo;
        _meta = meta;
    }

    public async Task<string> Handle(CreatePostCommand request, CancellationToken ct)
    {
        var connection = await _repo.GetByIdAsync(request.ConnectionId, ct)
            ?? throw new DomainException("Page connection not found.");

        if (connection.SocialNetwork == SocialNetwork.Instagram)
        {
            if (string.IsNullOrWhiteSpace(connection.InstagramAccountId))
                throw new DomainException("No Instagram business account linked to this page. Re-connect the page to auto-detect the Instagram account.");
            if (string.IsNullOrWhiteSpace(request.ImageUrl))
                throw new DomainException("Instagram posts require an image URL.");
            return await _meta.CreateInstagramPostAsync(connection.InstagramAccountId, connection.PageAccessToken, request.Message, request.ImageUrl, ct);
        }

        return await _meta.CreateFacebookPagePostAsync(connection.PageId, connection.PageAccessToken,
            request.Message, request.ImageUrl, request.ScheduledAt, ct);
    }
}
