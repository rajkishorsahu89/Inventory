using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Bonuses;
using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.CancelBonus;

public class CancelBonusCommandHandler : IRequestHandler<CancelBonusCommand>
{
    private readonly IBonusRepository _bonusRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CancelBonusCommandHandler(IBonusRepository bonusRepository, IUnitOfWork unitOfWork)
    {
        _bonusRepository = bonusRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CancelBonusCommand request, CancellationToken cancellationToken)
    {
        var bonus = await _bonusRepository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Bonus not found.");

        bonus.EnsureCanCancel();
        await _bonusRepository.Remove(bonus, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
