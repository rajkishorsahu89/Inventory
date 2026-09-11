using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;

public record ListOrganisationsQuery(string? Search = null, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<OrganisationSummaryDto>>;
