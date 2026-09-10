using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Departments;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Departments.DeleteDepartment;

public class DeleteDepartmentCommandHandler : IRequestHandler<DeleteDepartmentCommand>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDepartmentCommandHandler(IDepartmentRepository departmentRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetById(request.DepartmentId, cancellationToken)
            ?? throw new DomainException("Department not found.");

        if (await _employeeRepository.AnyWithDepartmentId(request.DepartmentId, cancellationToken))
            throw new DomainException($"Cannot delete '{department.Name}' — one or more employees are still assigned to it.");

        await _departmentRepository.Remove(department, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
