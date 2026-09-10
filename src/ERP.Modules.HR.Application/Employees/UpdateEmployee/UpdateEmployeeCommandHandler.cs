using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Branches;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.JobHistory;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdateEmployee;

public class UpdateEmployeeCommandHandler : IRequestHandler<UpdateEmployeeCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IEmployeeJobHistoryRepository _jobHistoryRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IBranchRepository branchRepository,
        IEmployeeJobHistoryRepository jobHistoryRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
        _branchRepository = branchRepository;
        _jobHistoryRepository = jobHistoryRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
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

        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        var (oldDepartmentId, oldDesignationId, oldBranchId, oldManagerId) =
            (employee.DepartmentId, employee.DesignationId, employee.BranchId, employee.ManagerId);

        employee.Update(
            request.FirstName, request.LastName, request.Email, request.DateOfJoining,
            request.DepartmentId, request.DesignationId, request.BranchId, request.ManagerId);

        var changes = new List<string>();
        if (oldDepartmentId != request.DepartmentId) changes.Add("Department changed");
        if (oldDesignationId != request.DesignationId) changes.Add("Designation changed");
        if (oldBranchId != request.BranchId) changes.Add("Branch changed");
        if (oldManagerId != request.ManagerId) changes.Add("Manager changed");

        if (changes.Count > 0)
        {
            var jobHistoryEntry = EmployeeJobHistory.Record(
                _tenantContext.TenantId, employee.Id, DateOnly.FromDateTime(DateTime.UtcNow),
                request.DepartmentId, request.DesignationId, request.BranchId, request.ManagerId, string.Join("; ", changes));
            await _jobHistoryRepository.Add(jobHistoryEntry, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
