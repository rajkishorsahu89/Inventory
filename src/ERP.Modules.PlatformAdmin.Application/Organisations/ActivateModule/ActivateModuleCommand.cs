using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateModule;

public record ActivateModuleCommand(Guid OrganisationId, string ModuleCode) : IRequest;
