using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.CancelSubscription;

public record CancelSubscriptionCommand(Guid OrganisationId) : IRequest;
