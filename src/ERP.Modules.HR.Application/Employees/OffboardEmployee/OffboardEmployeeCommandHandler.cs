using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Offboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.OffboardEmployee;

public class OffboardEmployeeCommandHandler : IRequestHandler<OffboardEmployeeCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IOffboardingTaskRepository _offboardingTaskRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public OffboardEmployeeCommandHandler(
        IEmployeeRepository employeeRepository, IOffboardingTaskRepository offboardingTaskRepository,
        ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _offboardingTaskRepository = offboardingTaskRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(OffboardEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.Offboard();

        // Same "seed the real checklist, not nothing" move CreateEmployeeCommandHandler
        // already makes for DefaultOnboardingTasks.
        foreach (var (title, category) in DefaultOffboardingTasks.Items)
        {
            var task = OffboardingTask.Create(_tenantContext.TenantId, employee.Id, title, category, dueDate: null);
            await _offboardingTaskRepository.Add(task, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
