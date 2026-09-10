using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.OffboardEmployee;

public class OffboardEmployeeCommandHandler : IRequestHandler<OffboardEmployeeCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OffboardEmployeeCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(OffboardEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.Offboard();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
