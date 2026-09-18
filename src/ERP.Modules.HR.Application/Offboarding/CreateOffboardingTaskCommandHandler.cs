using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class CreateOffboardingTaskCommandHandler : IRequestHandler<CreateOffboardingTaskCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IOffboardingTaskRepository _taskRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateOffboardingTaskCommandHandler(
        IEmployeeRepository employeeRepository,
        IOffboardingTaskRepository taskRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _taskRepository = taskRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateOffboardingTaskCommand request, CancellationToken cancellationToken)
    {
        if (await _employeeRepository.GetById(request.EmployeeId, cancellationToken) is null)
            throw new DomainException("Employee not found.");

        var category = Enum.Parse<OffboardingTaskCategory>(request.Category, ignoreCase: true);
        var task = OffboardingTask.Create(_tenantContext.TenantId, request.EmployeeId, request.Title, category, request.DueDate);

        await _taskRepository.Add(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return task.Id;
    }
}
