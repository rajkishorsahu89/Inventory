using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.UnmapEmployee;

public class UnmapEmployeeCommandHandler : IRequestHandler<UnmapEmployeeCommand>
{
    private readonly IEmployeeDeviceMappingRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UnmapEmployeeCommandHandler(IEmployeeDeviceMappingRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UnmapEmployeeCommand request, CancellationToken cancellationToken)
    {
        var mapping = await _repository.GetById(request.MappingId, cancellationToken)
            ?? throw new DomainException("Mapping not found.");

        await _repository.Remove(mapping, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
