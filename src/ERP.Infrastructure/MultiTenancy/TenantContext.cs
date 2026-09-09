using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.MultiTenancy;

// Resolves TenantId from the "tid" claim on the validated JWT (§6.6 of the
// architecture plan) — same claim regardless of whether Entra External ID or the
// self-managed fallback issued the token.
public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid TenantId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User.FindFirst("tid")?.Value;
            return Guid.TryParse(claim, out var tenantId)
                ? tenantId
                : throw new InvalidOperationException("No tenant resolved for the current request.");
        }
    }
}
