using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Skills;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.SelfReportSkill;

public class SelfReportSkillCommandHandler : IRequestHandler<SelfReportSkillCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ISkillRepository _skillRepository;
    private readonly IEmployeeSkillRepository _employeeSkillRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public SelfReportSkillCommandHandler(
        IEmployeeRepository employeeRepository,
        ISkillRepository skillRepository,
        IEmployeeSkillRepository employeeSkillRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _skillRepository = skillRepository;
        _employeeSkillRepository = employeeSkillRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(SelfReportSkillCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        Skill skill;

        if (request.SkillId.HasValue)
        {
            skill = await _skillRepository.GetById(request.SkillId.Value, cancellationToken)
                ?? throw new DomainException("Skill not found.");
        }
        else if (!string.IsNullOrWhiteSpace(request.SkillName))
        {
            var catalogSkill = await _skillRepository.GetByName(_tenantContext.TenantId, request.SkillName.Trim(), cancellationToken);
            if (catalogSkill is not null)
            {
                skill = catalogSkill;
            }
            else
            {
                skill = Skill.Create(_tenantContext.TenantId, request.SkillName.Trim(), null);
                await _skillRepository.Add(skill, cancellationToken);
            }
        }
        else
        {
            throw new DomainException("Either a skill ID or a skill name is required.");
        }

        var proficiency = Enum.Parse<ProficiencyLevel>(request.Proficiency, ignoreCase: true);

        var existing = await _employeeSkillRepository.GetByEmployeeAndSkill(request.EmployeeId, skill.Id, cancellationToken);
        if (existing is not null)
        {
            existing.UpdateProficiency(proficiency);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return existing.Id;
        }

        var employeeSkill = EmployeeSkill.Assign(_tenantContext.TenantId, request.EmployeeId, skill.Id, proficiency);
        await _employeeSkillRepository.Add(employeeSkill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return employeeSkill.Id;
    }
}
