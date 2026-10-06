using MediatR;

namespace ERP.Modules.Projects.Application.Projects.DeleteProject;

public record DeleteProjectCommand(Guid Id) : IRequest;
