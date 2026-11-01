using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.GeoFencing;

using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.DeleteGeoFenceZone;

public class DeleteGeoFenceZoneCommandHandler : IRequestHandler<DeleteGeoFenceZoneCommand>
{
    private readonly IGeoFenceZoneRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteGeoFenceZoneCommandHandler(IGeoFenceZoneRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteGeoFenceZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException($"Geo-fence zone {request.Id} not found.");

        _repository.Remove(zone);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
