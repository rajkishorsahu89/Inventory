using ERP.BuildingBlocks.Domain;
using PanValidator = ERP.BuildingBlocks.Compliance.Pan;
using TanValidator = ERP.BuildingBlocks.Compliance.Tan;

namespace ERP.Platform.Organisations;

// The tenant root — Organisation.Id is the TenantId used everywhere else (§4).
public class Organisation
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    // Statutory identifiers needed on Form 16/24Q as the deductor's identity — all
    // optional (an org exists before it ever runs payroll compliance exports), set
    // via UpdateComplianceProfile, never at Create/CreateWithId (those are signup-
    // time concerns, this is a later admin task).
    public string? Pan { get; private set; }
    public string? Tan { get; private set; }
    public string? RegisteredAddress { get; private set; }

    private Organisation()
    {
        // EF Core
    }

    public static Organisation Create(string name)
        => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.UtcNow
        };

    // For seeding/import scenarios where the id is already known (e.g. a JWT already
    // carries the tenant id it was issued for) rather than a fresh signup.
    public static Organisation CreateWithId(Guid id, string name)
        => new()
        {
            Id = id,
            Name = name,
            CreatedAt = DateTime.UtcNow
        };

    public void UpdateComplianceProfile(string? pan, string? tan, string? registeredAddress)
    {
        if (!PanValidator.IsValid(pan))
            throw new DomainException("PAN must be in the format AAAAA9999A.");
        if (!TanValidator.IsValid(tan))
            throw new DomainException("TAN must be in the format AAAA99999A.");

        Pan = string.IsNullOrWhiteSpace(pan) ? null : PanValidator.Normalize(pan);
        Tan = string.IsNullOrWhiteSpace(tan) ? null : TanValidator.Normalize(tan);
        RegisteredAddress = registeredAddress;
    }
}
