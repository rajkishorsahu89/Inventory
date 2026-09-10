using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.CreateEmployee;

public class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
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

        var employee = Employee.Create(
            _tenantContext.TenantId,
            request.FirstName,
            request.LastName,
            request.Email,
            request.DateOfJoining,
            request.DepartmentId,
            request.DesignationId,
            request.ManagerId);

        await _employeeRepository.Add(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return employee.Id;
    }
}
