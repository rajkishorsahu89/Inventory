using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class ReopenOffboardingTaskCommandHandler : IRequestHandler<ReopenOffboardingTaskCommand>
{
    private readonly IOffboardingTaskRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReopenOffboardingTaskCommandHandler(IOffboardingTaskRepository taskRepository, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReopenOffboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Offboarding task not found.");

        task.Reopen();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
