using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ExtendTrial;

public record ExtendTrialCommand(Guid OrganisationId, int AdditionalDays) : IRequest;
