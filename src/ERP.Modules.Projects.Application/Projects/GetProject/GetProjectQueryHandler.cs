using ERP.Modules.Projects.Application.Projects.GetProjects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.GetProject;

public class GetProjectQueryHandler : IRequestHandler<GetProjectQuery, ProjectDto?>
{
    private readonly IProjectReadService _readService;

    public GetProjectQueryHandler(IProjectReadService readService) => _readService = readService;

    public Task<ProjectDto?> Handle(GetProjectQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
