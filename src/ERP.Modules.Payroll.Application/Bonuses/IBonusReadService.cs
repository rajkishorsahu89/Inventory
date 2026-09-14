namespace ERP.Modules.Payroll.Application.Bonuses;

public interface IBonusReadService
{
    Task<IReadOnlyList<BonusDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BonusDto>> GetAll(CancellationToken cancellationToken);
}
