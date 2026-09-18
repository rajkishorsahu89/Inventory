using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Shifts;
using MediatR;

namespace ERP.Modules.HR.Application.Shifts.UpdateShift;

public class UpdateShiftCommandHandler : IRequestHandler<UpdateShiftCommand>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateShiftCommandHandler(IShiftRepository shiftRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateShiftCommand request, CancellationToken cancellationToken)
    {
        var shift = await _shiftRepository.GetById(request.ShiftId, cancellationToken)
            ?? throw new DomainException("Shift not found.");

        if (await _shiftRepository.ExistsByName(_tenantContext.TenantId, request.Name, request.ShiftId, cancellationToken))
            throw new DomainException($"A shift named '{request.Name}' already exists.");

        shift.Update(request.Name, request.StartTime, request.EndTime, request.GraceMinutes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
