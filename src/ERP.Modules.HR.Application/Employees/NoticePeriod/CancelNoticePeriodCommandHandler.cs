using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.NoticePeriod;

public class CancelNoticePeriodCommandHandler : IRequestHandler<CancelNoticePeriodCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CancelNoticePeriodCommandHandler(IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CancelNoticePeriodCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        employee.CancelNoticePeriod();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
