using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Designations;
using MediatR;

namespace ERP.Modules.HR.Application.Designations.CreateDesignation;

public class CreateDesignationCommandHandler : IRequestHandler<CreateDesignationCommand, Guid>
{
    private readonly IDesignationRepository _designationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateDesignationCommandHandler(IDesignationRepository designationRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _designationRepository = designationRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateDesignationCommand request, CancellationToken cancellationToken)
    {
        // Checked proactively, same reasoning as Department — a raw unique
        // constraint violation would surface as an unhandled 500 instead of a
        // clean 400.
        if (await _designationRepository.ExistsByName(_tenantContext.TenantId, request.Name, null, cancellationToken))
            throw new DomainException($"A designation named '{request.Name}' already exists.");

        var designation = Designation.Create(_tenantContext.TenantId, request.Name);

        await _designationRepository.Add(designation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return designation.Id;
    }
}
