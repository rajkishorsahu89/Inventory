using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Skills;
using MediatR;

namespace ERP.Modules.HR.Application.Skills.CreateSkill;

public class CreateSkillCommandHandler : IRequestHandler<CreateSkillCommand, Guid>
{
    private readonly ISkillRepository _skillRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSkillCommandHandler(ISkillRepository skillRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _skillRepository = skillRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateSkillCommand request, CancellationToken cancellationToken)
    {
        if (await _skillRepository.ExistsByName(_tenantContext.TenantId, request.Name, cancellationToken))
            throw new DomainException("A skill with this name already exists.");

        var skill = Skill.Create(_tenantContext.TenantId, request.Name, request.Category);

        await _skillRepository.Add(skill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return skill.Id;
    }
}
