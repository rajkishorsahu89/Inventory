using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Onboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public class DeleteOnboardingTaskCommandHandler : IRequestHandler<DeleteOnboardingTaskCommand>
{
    private readonly IOnboardingTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteOnboardingTaskCommandHandler(IOnboardingTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteOnboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Onboarding task not found.");

        await _taskRepository.Remove(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
