namespace ERP.BuildingBlocks.MultiTenancy;

// Resolved per-request from the JWT (see ERP.Api authentication, §6.6 of the architecture plan)
// and consumed by every module's EF Core global query filter (§4).
public interface ITenantContext
{
    Guid TenantId { get; }
}
