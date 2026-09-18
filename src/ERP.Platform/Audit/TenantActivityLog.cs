namespace ERP.Platform.Audit;

// Tenant-facing counterpart to PlatformAuditLog — that one records cross-tenant
// vendor-staff actions (module activation, trial extension), invisible to the
// tenant itself; this one records what a tenant's own users did inside their org
// (approved a payroll run, offboarded an employee, invited a teammate), so an org
// admin can answer "who did this" without contacting support. Append-only, same
// as PlatformAuditLog — no update/delete method.
public class TenantActivityLog
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string Action { get; private set; } = null!;
    public string Details { get; private set; } = null!;
    public DateTime OccurredAt { get; private set; }

    private TenantActivityLog()
    {
        // EF Core
    }

    public static TenantActivityLog Record(Guid tenantId, Guid userId, string action, string details)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Action = action,
            Details = details,
            OccurredAt = DateTime.UtcNow
        };
}
