using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.GeoFencing;
using MediatR;

namespace ERP.Modules.HR.Application.GeoFencing.CreateGeoFenceZone;

public class CreateGeoFenceZoneCommandHandler : IRequestHandler<CreateGeoFenceZoneCommand, Guid>
{
    private readonly IGeoFenceZoneRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateGeoFenceZoneCommandHandler(
        IGeoFenceZoneRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateGeoFenceZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = GeoFenceZone.Create(
            _tenantContext.TenantId,
            request.Name,
            request.Latitude,
            request.Longitude,
            request.RadiusMeters,
            request.BranchId);

        await _repository.Add(zone, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return zone.Id;
    }
}
