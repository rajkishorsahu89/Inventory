using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Designations;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdateEmployee;

public class UpdateEmployeeCommandHandler : IRequestHandler<UpdateEmployeeCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDesignationRepository _designationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateEmployeeCommandHandler(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        IDesignationRepository designationRepository,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _designationRepository = designationRepository;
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

        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.Update(
            request.FirstName, request.LastName, request.Email, request.DateOfJoining,
            request.DepartmentId, request.DesignationId, request.ManagerId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
