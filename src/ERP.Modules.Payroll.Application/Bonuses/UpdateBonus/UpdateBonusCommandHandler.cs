using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Bonuses;
using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.UpdateBonus;

public class UpdateBonusCommandHandler : IRequestHandler<UpdateBonusCommand>
{
    private readonly IBonusRepository _bonusRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateBonusCommandHandler(IBonusRepository bonusRepository, IUnitOfWork unitOfWork)
    {
        _bonusRepository = bonusRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateBonusCommand request, CancellationToken cancellationToken)
    {
        var bonus = await _bonusRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Bonus not found.");

        bonus.Update(request.Amount, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
