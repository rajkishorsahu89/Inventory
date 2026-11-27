using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.UpdateTask;

public class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand>
{
    private readonly IProjectTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTaskCommandHandler(IProjectTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken)
            ?? throw new DomainException("Task not found.");

        if (task.ProjectId != request.ProjectId)
            throw new DomainException("Task does not belong to this project.");

        task.Update(request.Title, request.Description, request.Priority, request.AssigneeId, request.DueDate, request.DependsOnTaskId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
