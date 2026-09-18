namespace ERP.Modules.Benefits.Domain.InsurancePlans;

public interface IInsurancePlanRepository
{
    Task<InsurancePlan?> GetById(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, Guid? excludeId, CancellationToken cancellationToken);
    Task Add(InsurancePlan plan, CancellationToken cancellationToken);
}
