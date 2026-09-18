using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using ERP.Modules.HR.Domain.Shifts;
using MediatR;

namespace ERP.Modules.HR.Application.Shifts.DeleteShift;

public class DeleteShiftCommandHandler : IRequestHandler<DeleteShiftCommand>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteShiftCommandHandler(IShiftRepository shiftRepository, IEmployeeRepository employeeRepository, IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteShiftCommand request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetById(request.ShiftId, cancellationToken)
            ?? throw new DomainException("Shift not found.");

        if (await _employeeRepository.AnyWithShiftId(request.ShiftId, cancellationToken))
            throw new DomainException($"Cannot delete '{shift.Name}' — one or more employees are still assigned to it.");

        await _shiftRepository.Remove(shift, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
