using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.DeactivateModule;

public record DeactivateModuleCommand(Guid OrganisationId, string ModuleCode) : IRequest;
