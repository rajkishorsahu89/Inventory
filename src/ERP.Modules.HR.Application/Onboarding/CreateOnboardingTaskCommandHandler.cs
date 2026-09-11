using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Onboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public class CreateOnboardingTaskCommandHandler : IRequestHandler<CreateOnboardingTaskCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IOnboardingTaskRepository _taskRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateOnboardingTaskCommandHandler(
        IEmployeeRepository employeeRepository,
        IOnboardingTaskRepository taskRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _taskRepository = taskRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateOnboardingTaskCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var category = Enum.Parse<OnboardingTaskCategory>(request.Category, ignoreCase: true);
        var task = OnboardingTask.Create(_tenantContext.TenantId, request.EmployeeId, request.Title, category, request.DueDate);

        await _taskRepository.Add(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return task.Id;
    }
}
