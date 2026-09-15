using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.SetDeviceEnabled;

public class SetDeviceEnabledCommandHandler : IRequestHandler<SetDeviceEnabledCommand>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public SetDeviceEnabledCommandHandler(IBiometricDeviceRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SetDeviceEnabledCommand request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Device not found.");

        if (request.Enabled)
            device.Enable();
        else
            device.Disable();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
