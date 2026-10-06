using ERP.Modules.Projects.Domain.Projects;
using MediatR;

namespace ERP.Modules.Projects.Application.Projects.CreateProject;

public record CreateProjectCommand(
    string Name,
    string Description,
    ProjectStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal? Budget,
    Guid? OwnerId) : IRequest<Guid>;
