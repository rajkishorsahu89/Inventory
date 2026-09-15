using ERP.BuildingBlocks.MultiTenancy;

namespace ERP.Workers;

// ITenantContext's only other implementation (ERP.Infrastructure.TenantContext)
// reads a "tid" claim off the current HTTP request — there is no HTTP request in a
// background worker. This one is mutable instead: BiometricPullSyncWorker creates a
// fresh DI scope per device and sets TenantId to that device's own TenantId before
// resolving anything that queries HrDbContext, so every existing tenant-scoped
// repository/handler (built against ITenantContext, never against HttpContext
// directly) works completely unchanged for cross-tenant background processing.
public class WorkerTenantContext : ITenantContext
{
    public Guid TenantId { get; set; }
}
