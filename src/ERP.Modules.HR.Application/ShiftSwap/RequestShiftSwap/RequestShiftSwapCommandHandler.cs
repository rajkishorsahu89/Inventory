using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.ShiftSwap;
using MediatR;

namespace ERP.Modules.HR.Application.ShiftSwap.RequestShiftSwap;

public class RequestShiftSwapCommandHandler : IRequestHandler<RequestShiftSwapCommand, Guid>
{
    private readonly IShiftSwapRequestRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RequestShiftSwapCommandHandler(
        IShiftSwapRequestRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(RequestShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var swap = ShiftSwapRequest.Create(
            _tenantContext.TenantId,
            request.RequestingEmployeeId,
            request.TargetEmployeeId,
            request.RequestingDate,
            request.TargetDate,
            request.Note);

        _repository.Add(swap);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return swap.Id;
    }
}
