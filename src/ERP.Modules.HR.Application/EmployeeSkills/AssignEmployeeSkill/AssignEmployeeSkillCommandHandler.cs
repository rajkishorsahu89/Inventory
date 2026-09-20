using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Skills;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.AssignEmployeeSkill;

// Re-assigning a skill an employee already has updates that same row's
// proficiency rather than throwing a duplicate error — the natural way this
// gets used is "re-rate this person's SQL skill", not "reject the second rating".
public class AssignEmployeeSkillCommandHandler : IRequestHandler<AssignEmployeeSkillCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ISkillRepository _skillRepository;
    private readonly IEmployeeSkillRepository _employeeSkillRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public AssignEmployeeSkillCommandHandler(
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

    public async Task<Guid> Handle(AssignEmployeeSkillCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");
        if (await _skillRepository.GetById(request.SkillId, cancellationToken) is null)
            throw new DomainException("Skill not found.");

        var proficiency = Enum.Parse<ProficiencyLevel>(request.Proficiency, ignoreCase: true);

        var existing = await _employeeSkillRepository.GetByEmployeeAndSkill(request.EmployeeId, request.SkillId, cancellationToken);
        if (existing is not null)
        {
            existing.UpdateProficiency(proficiency);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return existing.Id;
        }

        var employeeSkill = EmployeeSkill.Assign(_tenantContext.TenantId, request.EmployeeId, request.SkillId, proficiency);
        await _employeeSkillRepository.Add(employeeSkill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return employeeSkill.Id;
    }
}
