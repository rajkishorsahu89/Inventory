using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Onboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public class ReopenOnboardingTaskCommandHandler : IRequestHandler<ReopenOnboardingTaskCommand>
{
    private readonly IOnboardingTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReopenOnboardingTaskCommandHandler(IOnboardingTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReopenOnboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Onboarding task not found.");

        task.Reopen();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
