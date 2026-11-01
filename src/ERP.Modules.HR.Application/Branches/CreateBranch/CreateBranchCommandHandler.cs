using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Branches;
using MediatR;

namespace ERP.Modules.HR.Application.Branches.CreateBranch;

public class CreateBranchCommandHandler : IRequestHandler<CreateBranchCommand, Guid>
{
    private readonly IBranchRepository _branchRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateBranchCommandHandler(IBranchRepository branchRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        if (await _branchRepository.ExistsByName(_tenantContext.TenantId, request.Name, null, cancellationToken))
            throw new DomainException($"A branch named '{request.Name}' already exists.");

        var branch = Branch.Create(_tenantContext.TenantId, request.Name, request.Latitude, request.Longitude);
        await _branchRepository.Add(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return branch.Id;
    }
}
