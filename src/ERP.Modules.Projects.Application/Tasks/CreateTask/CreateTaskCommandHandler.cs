using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Projects.Domain.Projects;
using ERP.Modules.Projects.Domain.Tasks;
using MediatR;

namespace ERP.Modules.Projects.Application.Tasks.CreateTask;

public class CreateTaskCommandHandler : IRequestHandler<CreateTaskCommand, Guid>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectTaskRepository _taskRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTaskCommandHandler(
        IProjectRepository projectRepository, IProjectTaskRepository taskRepository,
        ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _taskRepository = taskRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        _ = await _projectRepository.GetById(request.ProjectId, cancellationToken)
            ?? throw new DomainException("Project not found.");

        var task = ProjectTask.Create(
            _tenantContext.TenantId, request.ProjectId, request.Title, request.Description,
            request.Priority, request.AssigneeId, request.DueDate, request.Status);

        await _taskRepository.Add(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return task.Id;
    }
}
