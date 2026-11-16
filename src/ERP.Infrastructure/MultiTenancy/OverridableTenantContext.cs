using ERP.BuildingBlocks.MultiTenancy;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.MultiTenancy;

// Wraps TenantContext so a background worker can inject a known TenantId into a
// scoped DI scope without having an HTTP request. HTTP-bound code (controllers,
// MediatR handlers invoked from a request) continues to work unchanged — it just
// reads the HTTP claim as before. Background workers call SetTenantId() after
// creating their scope to seed the override before dispatching any commands.
public class OverridableTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private Guid? _override;

    public OverridableTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void SetTenantId(Guid tenantId) => _override = tenantId;

    public Guid TenantId
    {
        get
        {
            if (_override.HasValue) return _override.Value;

            var claim = _httpContextAccessor.HttpContext?.User.FindFirst("tid")?.Value;
            return Guid.TryParse(claim, out var tenantId)
                ? tenantId
                : throw new InvalidOperationException("No tenant resolved for the current request.");
        }
    }
}
