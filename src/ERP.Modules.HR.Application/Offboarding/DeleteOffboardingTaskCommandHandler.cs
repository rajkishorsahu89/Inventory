using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class DeleteOffboardingTaskCommandHandler : IRequestHandler<DeleteOffboardingTaskCommand>
{
    private readonly IOffboardingTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteOffboardingTaskCommandHandler(IOffboardingTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteOffboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Offboarding task not found.");

        await _taskRepository.Remove(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
