using MediatR;

namespace ERP.Modules.HR.Application.Skills.GetSkills;

public class GetSkillsQueryHandler : IRequestHandler<GetSkillsQuery, IReadOnlyList<SkillDto>>
{
    private readonly ISkillReadService _readService;

    public GetSkillsQueryHandler(ISkillReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<SkillDto>> Handle(GetSkillsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
