using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationEntitlements;

public record GetOrganisationEntitlementsQuery(Guid OrganisationId) : IRequest<IReadOnlyList<ModuleEntitlementDto>>;
