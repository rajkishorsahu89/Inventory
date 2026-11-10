namespace ERP.Modules.HR.Domain.Skills;

public interface ISkillRepository
{
    Task<Skill?> GetById(Guid id, CancellationToken cancellationToken);
    Task<Skill?> GetByName(Guid tenantId, string name, CancellationToken cancellationToken);
    Task<bool> ExistsByName(Guid tenantId, string name, CancellationToken cancellationToken);
    Task Add(Skill skill, CancellationToken cancellationToken);
    Task Remove(Skill skill, CancellationToken cancellationToken);
}
