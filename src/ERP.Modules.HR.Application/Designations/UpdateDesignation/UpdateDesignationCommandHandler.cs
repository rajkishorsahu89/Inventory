using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Designations;
using MediatR;

namespace ERP.Modules.HR.Application.Designations.UpdateDesignation;

public class UpdateDesignationCommandHandler : IRequestHandler<UpdateDesignationCommand>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDesignationCommandHandler(IDesignationRepository designationRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateDesignationCommand request, CancellationToken cancellationToken)
    {
        var designation = await _designationRepository.GetById(request.DesignationId, cancellationToken)
            ?? throw new DomainException("Designation not found.");

        if (await _designationRepository.ExistsByName(_tenantContext.TenantId, request.Name, request.DesignationId, cancellationToken))
            throw new DomainException($"A designation named '{request.Name}' already exists.");

        designation.Rename(request.Name);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
