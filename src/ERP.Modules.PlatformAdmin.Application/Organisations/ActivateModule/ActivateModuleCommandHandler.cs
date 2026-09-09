using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using ERP.Platform.Entitlement;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.ActivateModule;

public class ActivateModuleCommandHandler : IRequestHandler<ActivateModuleCommand>
{
    private readonly IOrganisationAdminRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public ActivateModuleCommandHandler(
        IOrganisationAdminRepository repository,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(ActivateModuleCommand request, CancellationToken cancellationToken)
    {
        if (!await _repository.OrganisationExists(request.OrganisationId, cancellationToken))
            throw new DomainException("Organisation not found.");

        var existing = await _repository.GetModule(request.OrganisationId, request.ModuleCode, cancellationToken);
        if (existing is null)
        {
            await _repository.AddModule(OrganisationModule.Activate(request.OrganisationId, request.ModuleCode), cancellationToken);
        }
        else
        {
            existing.Reactivate();
        }

        await _repository.SaveChanges(cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Module.Activate",
            request.OrganisationId,
            $"Activated module '{request.ModuleCode}'.",
            cancellationToken);
    }
}
