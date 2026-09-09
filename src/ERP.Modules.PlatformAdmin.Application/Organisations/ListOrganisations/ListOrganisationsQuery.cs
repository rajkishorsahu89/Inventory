using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ListOrganisations;

public record ListOrganisationsQuery : IRequest<IReadOnlyList<OrganisationSummaryDto>>;
