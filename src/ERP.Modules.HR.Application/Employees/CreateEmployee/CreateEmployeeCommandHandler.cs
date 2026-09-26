using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Branches;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.JobHistory;
using ERP.Modules.HR.Domain.Onboarding;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.CreateEmployee;

public class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IEmployeeJobHistoryRepository _jobHistoryRepository;
    private readonly IOnboardingTaskRepository _onboardingTaskRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IBranchRepository branchRepository,
        IEmployeeJobHistoryRepository jobHistoryRepository,
        IOnboardingTaskRepository onboardingTaskRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _branchRepository = branchRepository;
        _jobHistoryRepository = jobHistoryRepository;
        _onboardingTaskRepository = onboardingTaskRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        if (request.DepartmentId is not null
            && await _departmentRepository.GetById(request.DepartmentId.Value, cancellationToken) is null)
        {
            throw new DomainException("Department not found.");
        }

        if (request.DesignationId is not null
            && await _designationRepository.GetById(request.DesignationId.Value, cancellationToken) is null)
        {
            throw new DomainException("Designation not found.");
        }

        if (request.BranchId is not null
            && await _branchRepository.GetById(request.BranchId.Value, cancellationToken) is null)
        {
            throw new DomainException("Branch not found.");
        }

        var employeeCode = $"EMP-{await _employeeRepository.Count(cancellationToken) + 1:D4}";

        var employee = Employee.Create(
            _tenantContext.TenantId,
            employeeCode,
            request.FirstName,
            request.LastName,
            request.Email,
            request.DateOfJoining,
            request.DepartmentId,
            request.DesignationId,
            request.BranchId,
            request.ManagerId);

        if (request.RoleName is not null)
        {
            employee.RequestInvite(request.RoleName);
        }

        await _employeeRepository.Add(employee, cancellationToken);

        var jobHistoryEntry = EmployeeJobHistory.Record(
            _tenantContext.TenantId, employee.Id, request.DateOfJoining,
            request.DepartmentId, request.DesignationId, request.BranchId, request.ManagerId, "Joined");
        await _jobHistoryRepository.Add(jobHistoryEntry, cancellationToken);

        foreach (var (title, category) in DefaultOnboardingTasks.Items)
        {
            var task = OnboardingTask.Create(_tenantContext.TenantId, employee.Id, title, category, dueDate: null);
            await _onboardingTaskRepository.Add(task, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return employee.Id;
    }
}
