using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.PlatformAdmin.Application.Audit;
using MediatR;

namespace ERP.Modules.PlatformAdmin.Application.Organisations.DeactivateModule;

public class DeactivateModuleCommandHandler : IRequestHandler<DeactivateModuleCommand>
{
    private readonly IOrganisationAdminRepository _repository;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPlatformAuditLogger _auditLogger;

    public DeactivateModuleCommandHandler(
        IOrganisationAdminRepository repository,
        ICurrentUserContext currentUserContext,
        IPlatformAuditLogger auditLogger)
    {
        _repository = repository;
        _currentUserContext = currentUserContext;
        _auditLogger = auditLogger;
    }

    public async Task Handle(DeactivateModuleCommand request, CancellationToken cancellationToken)
    {
        var module = await _repository.GetModule(request.OrganisationId, request.ModuleCode, cancellationToken)
            ?? throw new DomainException("This organisation does not have that module.");

        module.Deactivate();

        await _repository.SaveChanges(cancellationToken);

        await _auditLogger.Record(
            _currentUserContext.UserId,
            "Module.Deactivate",
            request.OrganisationId,
            $"Deactivated module '{request.ModuleCode}'.",
            cancellationToken);
    }
}
