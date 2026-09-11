using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Domain.Onboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public class CompleteOnboardingTaskCommandHandler : IRequestHandler<CompleteOnboardingTaskCommand>
{
    private readonly IOnboardingTaskRepository _taskRepository;
    private readonly ICurrentUserContext _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteOnboardingTaskCommandHandler(IOnboardingTaskRepository taskRepository, ICurrentUserContext currentUser, IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CompleteOnboardingTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetById(request.TaskId, cancellationToken);
        if (task is null || task.EmployeeId != request.EmployeeId)
            throw new DomainException("Onboarding task not found.");

        task.Complete(_currentUser.UserId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
