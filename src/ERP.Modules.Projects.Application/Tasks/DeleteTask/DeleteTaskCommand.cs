using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.DeleteTask;

public record DeleteTaskCommand(Guid ProjectId, Guid TaskId) : IRequest;
