namespace ERP.Platform.Audit;

// §10.1's "support & compliance tooling" — every cross-tenant admin action is
// recorded here, no exceptions. Append-only by design: no update/delete method.
public class PlatformAuditLog
{
    public Guid Id { get; private set; }
    public Guid PlatformUserId { get; private set; }
    public string Action { get; private set; } = null!;
    public Guid? TargetOrganisationId { get; private set; }
    public string Details { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }

    private PlatformAuditLog()
    {
        // EF Core
    }

    public static PlatformAuditLog Record(Guid platformUserId, string action, Guid? targetOrganisationId, string details)
        => new()
        {
            Id = Guid.NewGuid(),
            PlatformUserId = platformUserId,
            Action = action,
            TargetOrganisationId = targetOrganisationId,
            Details = details,
            OccurredAt = DateTime.UtcNow
        };
}
