using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using MediatR;

namespace ERP.Modules.Benefits.Application.InsurancePlans.ActivatePlan;

public class ActivatePlanCommandHandler : IRequestHandler<ActivatePlanCommand>
{
    private readonly IInsurancePlanRepository _planRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ActivatePlanCommandHandler(IInsurancePlanRepository planRepository, IUnitOfWork unitOfWork)
    {
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ActivatePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planRepository.GetById(request.PlanId, cancellationToken)
            ?? throw new DomainException("Plan not found.");

        plan.Activate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
