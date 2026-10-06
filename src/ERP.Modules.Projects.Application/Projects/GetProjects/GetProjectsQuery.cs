using MediatR;

namespace ERP.Modules.Projects.Application.Projects.GetProjects;

public record GetProjectsQuery : IRequest<IReadOnlyList<ProjectDto>>;
