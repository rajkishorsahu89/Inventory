using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Shifts;
using MediatR;

namespace ERP.Modules.HR.Application.Employees.AssignEmployeeShift;

public class AssignEmployeeShiftCommandHandler : IRequestHandler<AssignEmployeeShiftCommand>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AssignEmployeeShiftCommandHandler(IEmployeeRepository employeeRepository, IShiftRepository shiftRepository, IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _shiftRepository = shiftRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AssignEmployeeShiftCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetById(request.EmployeeId, cancellationToken)
            ?? throw new DomainException("Employee not found.");

        if (request.ShiftId is not null && await _shiftRepository.GetById(request.ShiftId.Value, cancellationToken) is null)
            throw new DomainException("Shift not found.");

        employee.AssignShift(request.ShiftId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
