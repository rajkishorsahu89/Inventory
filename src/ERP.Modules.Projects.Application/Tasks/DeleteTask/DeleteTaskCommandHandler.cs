using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.DeleteTask;

public class DeleteTaskCommandHandler : IRequestHandler<DeleteTaskCommand>
{
    private readonly IProjectTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTaskCommandHandler(IProjectTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken)
            ?? throw new DomainException("Task not found.");

        if (task.ProjectId != request.ProjectId)
            throw new DomainException("Task does not belong to this project.");

        _taskRepository.Remove(task);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
