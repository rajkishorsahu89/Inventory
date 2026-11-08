namespace ERP.Modules.HR.Application.GeoFencing;

public record GeoFenceZoneDto(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    int RadiusMeters,
    bool IsActive,
    Guid? BranchId);
