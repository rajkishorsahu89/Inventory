using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Branches;
using MediatR;

namespace ERP.Modules.HR.Application.Branches.UpdateBranch;

public class UpdateBranchCommandHandler : IRequestHandler<UpdateBranchCommand>
{
    private readonly IBranchRepository _branchRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateBranchCommandHandler(IBranchRepository branchRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateBranchCommand request, CancellationToken cancellationToken)
    {
        var branch = await _branchRepository.GetById(request.BranchId, cancellationToken)
            ?? throw new DomainException("Branch not found.");

        if (await _branchRepository.ExistsByName(_tenantContext.TenantId, request.Name, request.BranchId, cancellationToken))
            throw new DomainException($"A branch named '{request.Name}' already exists.");

        branch.Rename(request.Name);
        branch.SetLocation(request.Latitude, request.Longitude);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
