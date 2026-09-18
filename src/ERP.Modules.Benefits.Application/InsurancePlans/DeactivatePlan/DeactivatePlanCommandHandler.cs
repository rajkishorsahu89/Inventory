using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.DeactivatePlan;

public class DeactivatePlanCommandHandler : IRequestHandler<DeactivatePlanCommand>
{
    private readonly IInsurancePlanRepository _planRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivatePlanCommandHandler(IInsurancePlanRepository planRepository, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeactivatePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planRepository.GetById(request.PlanId, cancellationToken)
            ?? throw new DomainException("Plan not found.");

        plan.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
