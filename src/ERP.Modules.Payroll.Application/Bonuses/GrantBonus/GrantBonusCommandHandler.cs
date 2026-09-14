using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Payroll.Domain.Bonuses;
using MediatR;

namespace ERP.Modules.Payroll.Application.Bonuses.GrantBonus;

public class GrantBonusCommandHandler : IRequestHandler<GrantBonusCommand, Guid>
{
    private readonly IBonusRepository _bonusRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public GrantBonusCommandHandler(
        IBonusRepository bonusRepository, ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _bonusRepository = bonusRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(GrantBonusCommand request, CancellationToken cancellationToken)
    {
        var bonus = Bonus.Grant(_tenantContext.TenantId, request.EmployeeId, request.Amount, request.Reason, _currentUserContext.UserId);

        await _bonusRepository.Add(bonus, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return bonus.Id;
    }
}
