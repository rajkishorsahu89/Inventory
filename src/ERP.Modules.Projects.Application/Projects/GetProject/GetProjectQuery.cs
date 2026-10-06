using ERP.Modules.Projects.Application.Projects.GetProjects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.GetProject;

public record GetProjectQuery(Guid Id) : IRequest<ProjectDto?>;
