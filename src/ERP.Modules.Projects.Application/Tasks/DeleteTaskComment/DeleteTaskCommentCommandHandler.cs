using ERP.BuildingBlocks.Domain;
using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.DeleteTaskComment;

public class DeleteTaskCommentCommandHandler : IRequestHandler<DeleteTaskCommentCommand>
{
    private readonly ITaskCommentRepository _commentRepository;
    private readonly IProjectTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTaskCommentCommandHandler(
        ITaskCommentRepository commentRepository, IProjectTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _commentRepository = commentRepository;
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteTaskCommentCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken)
            ?? throw new DomainException("Task not found.");

        if (task.ProjectId != request.ProjectId)
            throw new DomainException("Task does not belong to this project.");

        var comment = await _commentRepository.GetById(request.CommentId, cancellationToken)
            ?? throw new DomainException("Comment not found.");

        if (comment.TaskId != request.TaskId)
            throw new DomainException("Comment does not belong to this task.");

        _commentRepository.Remove(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
