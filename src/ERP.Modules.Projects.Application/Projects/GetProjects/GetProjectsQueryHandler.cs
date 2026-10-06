using MediatR;

namespace ERP.Modules.Projects.Application.Projects.GetProjects;

public class GetProjectsQueryHandler : IRequestHandler<GetProjectsQuery, IReadOnlyList<ProjectDto>>
{
    private readonly IProjectReadService _readService;

    public GetProjectsQueryHandler(IProjectReadService readService) => _readService = readService;

    public Task<IReadOnlyList<ProjectDto>> Handle(GetProjectsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
