using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.AddTaskComment;

public class AddTaskCommentCommandHandler : IRequestHandler<AddTaskCommentCommand, Guid>
{
    private readonly IProjectTaskRepository _taskRepository;
    private readonly ITaskCommentRepository _commentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public AddTaskCommentCommandHandler(
        IProjectTaskRepository taskRepository, ITaskCommentRepository commentRepository,
        ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _commentRepository = commentRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddTaskCommentCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken)
            ?? throw new DomainException("Task not found.");

        if (task.ProjectId != request.ProjectId)
            throw new DomainException("Task does not belong to this project.");

        var comment = TaskComment.Create(
            _tenantContext.TenantId, request.TaskId, request.Text, _currentUserContext.UserId, _currentUserContext.DisplayName);

        await _commentRepository.Add(comment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return comment.Id;
    }
}
