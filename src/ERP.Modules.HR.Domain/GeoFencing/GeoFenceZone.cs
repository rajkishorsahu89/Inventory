using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.GeoFencing;

public class GeoFenceZone : Entity
{
    public string Name { get; private set; } = null!;
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }
    public int RadiusMeters { get; private set; }
    public bool IsActive { get; private set; }
    // Null = applies org-wide; set = applies only to employees assigned to this branch.
    public Guid? BranchId { get; private set; }

    private GeoFenceZone() { }

    public static GeoFenceZone Create(Guid tenantId, string name, double latitude, double longitude, int radiusMeters, Guid? branchId = null)
    {
        Validate(name, latitude, longitude, radiusMeters);
        return new GeoFenceZone
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Latitude = latitude,
            Longitude = longitude,
            RadiusMeters = radiusMeters,
            IsActive = true,
            BranchId = branchId,
        };
    }

    public void Update(string name, double latitude, double longitude, int radiusMeters, bool isActive, Guid? branchId = null)
    {
        Validate(name, latitude, longitude, radiusMeters);
        Name = name;
        Latitude = latitude;
        Longitude = longitude;
        RadiusMeters = radiusMeters;
        IsActive = isActive;
        BranchId = branchId;
    }

    // Returns distance in metres between this zone's centre and the given point using
    // the Haversine formula (spherical earth approximation — accurate enough for
    // enterprise attendance within a building or campus).
    public double DistanceTo(double latitude, double longitude)
    {
        const double R = 6_371_000;
        var dLat = ToRad(latitude - Latitude);
        var dLon = ToRad(longitude - Longitude);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(ToRad(Latitude)) * Math.Cos(ToRad(latitude))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public bool Contains(double latitude, double longitude) =>
        DistanceTo(latitude, longitude) <= RadiusMeters;

    private static double ToRad(double deg) => deg * Math.PI / 180;

    private static void Validate(string name, double latitude, double longitude, int radiusMeters)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Zone name is required.");
        if (latitude < -90 || latitude > 90)
            throw new DomainException("Latitude must be between -90 and 90.");
        if (longitude < -180 || longitude > 180)
            throw new DomainException("Longitude must be between -180 and 180.");
        if (radiusMeters <= 0)
            throw new DomainException("Radius must be greater than zero.");
    }
}
