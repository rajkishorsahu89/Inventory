using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Reimbursements;
using MediatR;

namespace ERP.Modules.Payroll.Application.Reimbursements.SetReimbursementPolicy;

public class SetReimbursementPolicyCommandHandler : IRequestHandler<SetReimbursementPolicyCommand>
{
    private readonly IReimbursementPolicyRepository _policyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SetReimbursementPolicyCommandHandler(
        IReimbursementPolicyRepository policyRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _policyRepository = policyRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SetReimbursementPolicyCommand request, CancellationToken cancellationToken)
    {
        var category = Enum.Parse<ReimbursementCategory>(request.Category, ignoreCase: true);

        var existing = await _policyRepository.GetByCategory(_tenantContext.TenantId, category, cancellationToken);
        if (existing is not null)
        {
            existing.Update(request.AutoApproveLimit, request.ReceiptRequiredAbove);
        }
        else
        {
            await _policyRepository.Add(
                ReimbursementPolicy.Create(_tenantContext.TenantId, category, request.AutoApproveLimit, request.ReceiptRequiredAbove),
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
