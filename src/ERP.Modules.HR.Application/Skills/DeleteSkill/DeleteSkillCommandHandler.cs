using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Skills;
using MediatR;

namespace ERP.Modules.HR.Application.Skills.DeleteSkill;

public class DeleteSkillCommandHandler : IRequestHandler<DeleteSkillCommand>
{
    private readonly ISkillRepository _skillRepository;
    private readonly IEmployeeSkillRepository _employeeSkillRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteSkillCommandHandler(
        ISkillRepository skillRepository, IEmployeeSkillRepository employeeSkillRepository, IUnitOfWork unitOfWork)
    {
        _skillRepository = skillRepository;
        _employeeSkillRepository = employeeSkillRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteSkillCommand request, CancellationToken cancellationToken)
    {
        var skill = await _skillRepository.GetById(request.SkillId, cancellationToken)
            ?? throw new DomainException("Skill not found.");

        if (await _employeeSkillRepository.AnyForSkill(request.SkillId, cancellationToken))
            throw new DomainException("This skill is currently assigned to one or more employees.");

        await _skillRepository.Remove(skill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
