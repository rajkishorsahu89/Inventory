using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.WhatsAppTemplates;
using ERP.Modules.Crm.Domain.SocialPages;
using MediatR;

namespace ERP.Modules.Crm.Application.SocialPages.ConnectPage;

public class ConnectPageCommandHandler : IRequestHandler<ConnectPageCommand, SocialPageDto>
{
    private readonly ISocialPageRepository _repo;
    private readonly IMetaGraphClient _meta;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public ConnectPageCommandHandler(ISocialPageRepository repo, IMetaGraphClient meta, ITenantContext tenant, IUnitOfWork uow)
    {
        _repo = repo;
        _meta = meta;
        _tenant = tenant;
        _uow = uow;
    }

    public async Task<SocialPageDto> Handle(ConnectPageCommand request, CancellationToken ct)
    {
        if (!Enum.TryParse<SocialNetwork>(request.SocialNetwork, true, out var network))
            throw new DomainException($"Unknown social network: {request.SocialNetwork}");

        string? igAccountId = null;
        if (network == SocialNetwork.Facebook)
            igAccountId = await _meta.GetInstagramAccountIdAsync(request.PageId, request.PageAccessToken, ct);

        var connection = SocialPageConnection.Connect(
            _tenant.TenantId, network, request.PageId, request.PageName,
            request.PageAccessToken, igAccountId);

        await _repo.AddAsync(connection, ct);
        await _uow.SaveChangesAsync(ct);

        return new SocialPageDto(connection.Id, connection.SocialNetwork.ToString(),
            connection.PageId, connection.PageName, connection.InstagramAccountId, connection.ConnectedAt);
    }
}
