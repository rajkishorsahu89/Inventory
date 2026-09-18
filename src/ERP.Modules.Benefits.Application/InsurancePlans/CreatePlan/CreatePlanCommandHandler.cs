using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.CreatePlan;

public class CreatePlanCommandHandler : IRequestHandler<CreatePlanCommand, Guid>
{
    private readonly IInsurancePlanRepository _planRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreatePlanCommandHandler(IInsurancePlanRepository planRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreatePlanCommand request, CancellationToken cancellationToken)
    {
        if (await _planRepository.ExistsByName(_tenantContext.TenantId, request.Name, null, cancellationToken))
            throw new DomainException($"A plan named '{request.Name}' already exists.");

        var plan = InsurancePlan.Create(_tenantContext.TenantId, request.Name, request.Provider, request.Type, request.CoverageAmount, request.MonthlyPremium);

        await _planRepository.Add(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return plan.Id;
    }
}
