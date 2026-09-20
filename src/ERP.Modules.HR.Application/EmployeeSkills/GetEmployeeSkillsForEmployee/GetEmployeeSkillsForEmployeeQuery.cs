using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.GetEmployeeSkillsForEmployee;

public record GetEmployeeSkillsForEmployeeQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeSkillDto>>;
