namespace ERP.Modules.HR.Application.Skills;

public interface ISkillReadService
{
    Task<IReadOnlyList<SkillDto>> GetAll(CancellationToken cancellationToken);
}
