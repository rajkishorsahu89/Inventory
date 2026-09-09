namespace ERP.Platform.Entitlement;

// §3.2 of the architecture plan, simplified for Phase 1: module catalog is a set of
// well-known codes (e.g. "HR", "PAYROLL") rather than a separate reference table.
public class OrganisationModule
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string ModuleCode { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private OrganisationModule()
    {
        // EF Core
    }

    public static OrganisationModule Activate(Guid organisationId, string moduleCode)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            ModuleCode = moduleCode,
            IsActive = true
        };

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;
}
