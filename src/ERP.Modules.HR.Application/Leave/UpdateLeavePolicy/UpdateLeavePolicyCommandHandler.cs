using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Leave;
using MediatR;

namespace ERP.Modules.HR.Application.Leave.UpdateLeavePolicy;

public class UpdateLeavePolicyCommandHandler : IRequestHandler<UpdateLeavePolicyCommand>
{
    private readonly ILeavePolicyRepository _leavePolicyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLeavePolicyCommandHandler(ILeavePolicyRepository leavePolicyRepository, IUnitOfWork unitOfWork)
    {
        _leavePolicyRepository = leavePolicyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateLeavePolicyCommand request, CancellationToken cancellationToken)
    {
        var policy = await _leavePolicyRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Leave type not found.");

        policy.Update(request.Name, request.AnnualDays, request.CarryForwardLimit);
        if (request.IsActive) policy.Activate();
        else policy.Deactivate();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
