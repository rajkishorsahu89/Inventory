namespace ERP.BuildingBlocks.Identity;

// Resolved per-request from the JWT's NameIdentifier claim (§6.6), mirroring
// ITenantContext — Application handlers need "who is doing this" without depending
// on HttpContext directly.
public interface ICurrentUserContext
{
    Guid UserId { get; }
    string DisplayName { get; }
}
