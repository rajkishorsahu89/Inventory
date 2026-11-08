using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.GeoFencing;
using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.UpdateGeoFenceZone;

public class UpdateGeoFenceZoneCommandHandler : IRequestHandler<UpdateGeoFenceZoneCommand>
{
    private readonly IGeoFenceZoneRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateGeoFenceZoneCommandHandler(IGeoFenceZoneRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateGeoFenceZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = await _repository.GetById(request.Id, cancellationToken)
            ?? throw new DomainException($"Geo-fence zone {request.Id} not found.");

        zone.Update(request.Name, request.Latitude, request.Longitude, request.RadiusMeters, request.IsActive, request.BranchId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
