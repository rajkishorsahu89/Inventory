using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.SetEmployeeProbation;

public class SetEmployeeProbationCommandHandler : IRequestHandler<SetEmployeeProbationCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SetEmployeeProbationCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SetEmployeeProbationCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.SetProbation(request.ProbationEndDate);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
