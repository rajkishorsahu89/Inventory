using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Security;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.SetVendorApiCredential;

public class SetVendorApiCredentialCommandHandler : IRequestHandler<SetVendorApiCredentialCommand>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly ISecretProtector _secretProtector;
    private readonly IUnitOfWork _unitOfWork;

    public SetVendorApiCredentialCommandHandler(
        IBiometricDeviceRepository repository, ISecretProtector secretProtector, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _secretProtector = secretProtector;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SetVendorApiCredentialCommand request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException("Device not found.");

        var protectedCredential = string.IsNullOrWhiteSpace(request.VendorApiCredential)
            ? null
            : _secretProtector.Protect(request.VendorApiCredential);

        device.SetVendorApiCredential(protectedCredential);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
