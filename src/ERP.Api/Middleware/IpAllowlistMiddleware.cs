using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Organisations;
using Microsoft.Extensions.Caching.Memory;
using System.Net;

namespace ERP.Api.Middleware;

// Enforces the per-org IP allowlist (stored in Organisation.IpAllowlist as
// comma-separated CIDRs). Only applies to authenticated requests that carry a
// tenant claim — anonymous endpoints (login, signup, public supplier portal)
// are always let through. If the allowlist is null/empty no IP check is done.
// Cache TTL is 5 minutes to avoid a DB hit on every request.
public class IpAllowlistMiddleware(RequestDelegate next)
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task InvokeAsync(HttpContext context, IOrganisationSecurityPolicyService securityPolicy,
        ITenantContext tenantContext, IMemoryCache cache)
    {
        // Only check authenticated requests that resolved a tenant.
        if (context.User.Identity?.IsAuthenticated == true && tenantContext.TenantId != Guid.Empty)
        {
            var cacheKey = $"ip_allowlist:{tenantContext.TenantId}";
            if (!cache.TryGetValue(cacheKey, out IReadOnlyList<string>? cidrs))
            {
                cidrs = await securityPolicy.GetAllowedCidrs(tenantContext.TenantId, CancellationToken.None);
                cache.Set(cacheKey, cidrs, CacheTtl);
            }

            if (cidrs is { Count: > 0 })
            {
                var remoteIp = context.Connection.RemoteIpAddress;
                if (remoteIp is null || !IsAllowed(remoteIp, cidrs))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new { error = "Access from your IP address is not permitted." });
                    return;
                }
            }
        }

        await next(context);
    }

    private static bool IsAllowed(IPAddress ip, IReadOnlyList<string> cidrs)
    {
        // Normalise IPv4-mapped IPv6 (::ffff:x.x.x.x) to plain IPv4 so CIDR checks work.
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        foreach (var cidr in cidrs)
        {
            if (MatchesCidr(ip, cidr.Trim()))
                return true;
        }
        return false;
    }

    private static bool MatchesCidr(IPAddress ip, string cidr)
    {
        var slash = cidr.IndexOf('/');
        if (slash < 0)
            return IPAddress.TryParse(cidr, out var single) && ip.Equals(single);

        if (!IPAddress.TryParse(cidr[..slash], out var network))
            return false;
        if (!int.TryParse(cidr[(slash + 1)..], out var prefixLen))
            return false;

        var ipBytes = ip.GetAddressBytes();
        var netBytes = network.GetAddressBytes();
        if (ipBytes.Length != netBytes.Length) return false;

        // Build mask and compare masked bytes.
        var fullBytes = prefixLen / 8;
        var remainBits = prefixLen % 8;

        for (var i = 0; i < fullBytes && i < ipBytes.Length; i++)
            if (ipBytes[i] != netBytes[i]) return false;

        if (remainBits > 0 && fullBytes < ipBytes.Length)
        {
            var mask = (byte)(0xFF << (8 - remainBits));
            if ((ipBytes[fullBytes] & mask) != (netBytes[fullBytes] & mask)) return false;
        }

        return true;
    }
}
