using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Application.WhatsAppTemplates;
using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.DeletePost;

public class DeletePostCommandHandler : IRequestHandler<DeletePostCommand>
{
    private readonly ISocialPageRepository _repo;
    private readonly IMetaGraphClient _meta;

    public DeletePostCommandHandler(ISocialPageRepository repo, IMetaGraphClient meta)
    {
        _repo = repo;
        _meta = meta;
    }

    public async Task Handle(DeletePostCommand request, CancellationToken ct)
    {
        var connection = await _repo.GetByIdAsync(request.ConnectionId, ct)
            ?? throw new DomainException("Page connection not found.");

        if (connection.SocialNetwork == SocialNetwork.Instagram)
            await _meta.DeleteInstagramPostAsync(request.PostId, connection.PageAccessToken, ct);
        else
            await _meta.DeleteFacebookPagePostAsync(request.PostId, connection.PageAccessToken, ct);
    }
}
