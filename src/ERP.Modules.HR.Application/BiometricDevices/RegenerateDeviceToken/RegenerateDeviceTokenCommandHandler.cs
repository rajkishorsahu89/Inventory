using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.RegenerateDeviceToken;

public class RegenerateDeviceTokenCommandHandler : IRequestHandler<RegenerateDeviceTokenCommand, string>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public RegenerateDeviceTokenCommandHandler(IBiometricDeviceRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<string> Handle(RegenerateDeviceTokenCommand request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Device not found.");

        var rawToken = device.RegenerateToken();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return rawToken;
    }
}
