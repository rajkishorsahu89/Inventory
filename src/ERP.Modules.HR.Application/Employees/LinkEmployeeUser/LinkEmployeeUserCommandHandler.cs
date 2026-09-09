using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Persistence;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.LinkEmployeeUser;

public class LinkEmployeeUserCommandHandler : IRequestHandler<LinkEmployeeUserCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LinkEmployeeUserCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(LinkEmployeeUserCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.LinkUser(request.UserId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
