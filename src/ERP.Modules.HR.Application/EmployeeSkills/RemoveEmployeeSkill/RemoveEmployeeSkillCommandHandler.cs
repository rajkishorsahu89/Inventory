using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Skills;
using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.RemoveEmployeeSkill;

public class RemoveEmployeeSkillCommandHandler : IRequestHandler<RemoveEmployeeSkillCommand>
{
    private readonly IEmployeeSkillRepository _employeeSkillRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveEmployeeSkillCommandHandler(IEmployeeSkillRepository employeeSkillRepository, IUnitOfWork unitOfWork)
    {
        _employeeSkillRepository = employeeSkillRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RemoveEmployeeSkillCommand request, CancellationToken cancellationToken)
    {
        var employeeSkill = await _employeeSkillRepository.GetById(request.EmployeeSkillId, cancellationToken)
            ?? throw new DomainException("Employee skill not found.");

        await _employeeSkillRepository.Remove(employeeSkill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
