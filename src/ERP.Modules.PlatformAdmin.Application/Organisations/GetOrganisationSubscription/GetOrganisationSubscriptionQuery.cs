using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.GetOrganisationSubscription;

public record GetOrganisationSubscriptionQuery(Guid OrganisationId) : IRequest<SubscriptionDto?>;
