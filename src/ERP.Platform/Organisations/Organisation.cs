namespace ERP.Platform.Organisations;

// The tenant root — Organisation.Id is the TenantId used everywhere else (§4).
public class Organisation
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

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
}
