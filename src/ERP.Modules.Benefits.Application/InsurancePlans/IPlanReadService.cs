namespace ERP.Modules.Benefits.Application.InsurancePlans;

public interface IPlanReadService
{
    Task<IReadOnlyList<PlanDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<PlanDto>> GetActive(CancellationToken cancellationToken);
    Task<PlanDto?> GetById(Guid id, CancellationToken cancellationToken);
}
