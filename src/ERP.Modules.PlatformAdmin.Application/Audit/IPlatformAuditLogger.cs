namespace ERP.Modules.PlatformAdmin.Application.Audit;

// §10.2: "every such bypass should be audit-logged given the sensitivity" — every
// mutating PlatformAdmin command calls this, no exceptions.
public interface IPlatformAuditLogger
{
    Task Record(Guid platformUserId, string action, Guid? targetOrganisationId, string details, CancellationToken cancellationToken);
}
