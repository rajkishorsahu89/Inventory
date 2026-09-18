using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.UpdatePlan;

public class UpdatePlanCommandHandler : IRequestHandler<UpdatePlanCommand>
{
    private readonly IInsurancePlanRepository _planRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdatePlanCommandHandler(IInsurancePlanRepository planRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdatePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planRepository.GetById(request.PlanId, cancellationToken)
            ?? throw new DomainException("Plan not found.");

        if (await _planRepository.ExistsByName(_tenantContext.TenantId, request.Name, request.PlanId, cancellationToken))
            throw new DomainException($"A plan named '{request.Name}' already exists.");

        plan.Update(request.Name, request.Provider, request.Type, request.CoverageAmount, request.MonthlyPremium);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
