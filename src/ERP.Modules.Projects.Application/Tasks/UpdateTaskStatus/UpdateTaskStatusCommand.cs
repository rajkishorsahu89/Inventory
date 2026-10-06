using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.UpdateTaskStatus;

public record UpdateTaskStatusCommand(Guid ProjectId, Guid TaskId, ProjectTaskStatus Status) : IRequest;
