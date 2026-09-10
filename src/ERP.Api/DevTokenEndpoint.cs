using System.Security.Claims;
using ERP.Platform.Subscriptions;

namespace ERP.Api;

// Development-only convenience: issues a JWT signed with the local dev key so the
// API can be exercised without a real Entra External ID tenant configured. Signup
// itself (SubscriptionService.SignUp — Organisation, trial, module activation,
// Admin role, §3.7) is the same real path /api/signup uses; only the identity
// generation and token issuance here are a stand-in for a real IdP.
public static class DevTokenEndpoint
{
    private const string DefaultPlanCode = "HRMS_ENTERPRISE";

    public static void MapDevTokenEndpoint(this WebApplication app)
    {
        app.MapPost("/api/dev/token", async (
            IConfiguration configuration,
            SubscriptionService subscriptionService,
            Guid? tenantId,
            CancellationToken cancellationToken) =>
        {
            var organisationId = tenantId ?? Guid.NewGuid();
            var userId = Guid.NewGuid();

            await subscriptionService.SignUp(
                organisationId, userId, "Dev Organisation", DefaultPlanCode,
                $"dev+{userId:N}@example.com", "DevPassword123!", "Dev", "User", cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims);
            return Results.Ok(new { access_token = token, tenantId = organisationId });
        });

        // Platform staff, not a tenant user (§10.2) — no "tid" claim, no entitlement
        // seeding, since PlatformAdmin operates cross-tenant. Stands in for what a
        // real deployment issues via Entra ID workforce accounts (never the
        // customer-facing signup flow).
        app.MapPost("/api/dev/platform-staff-token", (IConfiguration configuration) =>
        {
            var claims = new[]
            {
                new Claim("platform_staff", "true"),
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
            };

            var token = JwtTokenIssuer.Issue(configuration, claims);
            return Results.Ok(new { access_token = token });
        });

        app.MapGet("/api/dev/whoami", (ClaimsPrincipal user) =>
            Results.Ok(user.Claims.Select(c => new { c.Type, c.Value }))).RequireAuthorization();
    }
}
