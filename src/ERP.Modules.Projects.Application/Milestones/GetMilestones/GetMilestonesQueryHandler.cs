using MediatR;

namespace ERP.Modules.Projects.Application.Milestones.GetMilestones;

public class GetMilestonesQueryHandler : IRequestHandler<GetMilestonesQuery, IReadOnlyList<MilestoneDto>>
{
    private readonly IMilestoneReadService _readService;

    public GetMilestonesQueryHandler(IMilestoneReadService readService) => _readService = readService;

    public Task<IReadOnlyList<MilestoneDto>> Handle(GetMilestonesQuery request, CancellationToken cancellationToken)
        => _readService.GetByProject(request.ProjectId, cancellationToken);
}
