using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.UpdateDevice;

public class UpdateDeviceCommandHandler : IRequestHandler<UpdateDeviceCommand>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDeviceCommandHandler(IBiometricDeviceRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateDeviceCommand request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Device not found.");

        device.UpdateConfig(request.Label, request.BranchId, request.SyncMode);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
