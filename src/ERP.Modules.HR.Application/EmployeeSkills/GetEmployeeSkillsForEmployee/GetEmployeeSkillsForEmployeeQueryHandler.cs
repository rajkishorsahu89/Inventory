using MediatR;

namespace ERP.Modules.HR.Application.EmployeeSkills.GetEmployeeSkillsForEmployee;

public class GetEmployeeSkillsForEmployeeQueryHandler : IRequestHandler<GetEmployeeSkillsForEmployeeQuery, IReadOnlyList<EmployeeSkillDto>>
{
    private readonly IEmployeeSkillReadService _readService;

    public GetEmployeeSkillsForEmployeeQueryHandler(IEmployeeSkillReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<EmployeeSkillDto>> Handle(GetEmployeeSkillsForEmployeeQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
