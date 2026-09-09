using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;

public class ListOrganisationsQueryHandler : IRequestHandler<ListOrganisationsQuery, IReadOnlyList<OrganisationSummaryDto>>
{
    private readonly IOrganisationAdminReadService _readService;

    public ListOrganisationsQueryHandler(IOrganisationAdminReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<OrganisationSummaryDto>> Handle(ListOrganisationsQuery request, CancellationToken cancellationToken)
        => _readService.ListOrganisations(cancellationToken);
}
