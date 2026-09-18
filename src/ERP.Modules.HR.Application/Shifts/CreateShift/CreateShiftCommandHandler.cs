using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.Shifts;
using MediatR;

namespace ERP.Modules.HR.Application.Shifts.CreateShift;

public class CreateShiftCommandHandler : IRequestHandler<CreateShiftCommand, Guid>
{
    private readonly IShiftRepository _shiftRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateShiftCommandHandler(IShiftRepository shiftRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _shiftRepository = shiftRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateShiftCommand request, CancellationToken cancellationToken)
    {
        if (await _shiftRepository.ExistsByName(_tenantContext.TenantId, request.Name, null, cancellationToken))
            throw new DomainException($"A shift named '{request.Name}' already exists.");

        var shift = Shift.Create(_tenantContext.TenantId, request.Name, request.StartTime, request.EndTime, request.GraceMinutes);

        await _shiftRepository.Add(shift, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return shift.Id;
    }
}
