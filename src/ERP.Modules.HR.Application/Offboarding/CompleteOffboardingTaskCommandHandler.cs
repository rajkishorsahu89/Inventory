using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class CompleteOffboardingTaskCommandHandler : IRequestHandler<CompleteOffboardingTaskCommand>
{
    private readonly IOffboardingTaskRepository _taskRepository;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteOffboardingTaskCommandHandler(IOffboardingTaskRepository taskRepository, ICurrentUserContext currentUser, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CompleteOffboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Offboarding task not found.");

        task.Complete(_currentUser.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
