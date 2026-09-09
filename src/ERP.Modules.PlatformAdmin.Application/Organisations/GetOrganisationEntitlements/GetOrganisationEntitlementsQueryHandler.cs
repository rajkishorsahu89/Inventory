using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationEntitlements;

public class GetOrganisationEntitlementsQueryHandler
    : IRequestHandler<GetOrganisationEntitlementsQuery, IReadOnlyList<ModuleEntitlementDto>>
{
    private readonly IOrganisationAdminReadService _readService;

    public GetOrganisationEntitlementsQueryHandler(IOrganisationAdminReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ModuleEntitlementDto>> Handle(GetOrganisationEntitlementsQuery request, CancellationToken cancellationToken)
        => _readService.GetEntitlements(request.OrganisationId, cancellationToken);
}
