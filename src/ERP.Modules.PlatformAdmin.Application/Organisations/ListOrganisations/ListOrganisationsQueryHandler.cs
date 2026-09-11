using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;

public class ListOrganisationsQueryHandler : IRequestHandler<ListOrganisationsQuery, PagedResult<OrganisationSummaryDto>>
{
    private readonly IOrganisationAdminReadService _readService;

    public ListOrganisationsQueryHandler(IOrganisationAdminReadService readService)
    {
        _readService = readService;
    }

    public Task<PagedResult<OrganisationSummaryDto>> Handle(ListOrganisationsQuery request, CancellationToken cancellationToken)
        => _readService.ListOrganisations(request.Search, request.Page, request.PageSize, cancellationToken);
}
