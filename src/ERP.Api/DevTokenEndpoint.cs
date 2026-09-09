using System.Security.Claims;
using System.Text;
using ERP.Platform.Entitlement;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace ERP.Api;

// Development-only convenience: issues a JWT signed with the local dev key, and
// seeds the tenant/user with HR module + Employee permissions so the token is
// immediately usable — no real Entra External ID tenant or manual DB seeding
// required. Never exposed outside Development (see Program.cs).
public static class DevTokenEndpoint
{
    public static void MapDevTokenEndpoint(this WebApplication app)
    {
        app.MapPost("/api/dev/token", async (
            IConfiguration configuration,
            DevTenantSeeder seeder,
            Guid? tenantId,
            CancellationToken cancellationToken) =>
        {
            var organisationId = tenantId ?? Guid.NewGuid();
            var userId = Guid.NewGuid();

            await seeder.EnsureDevTenant(
                organisationId,
                userId,
                moduleCode: "HR",
                permissionCodes:
                [
                    "Employee.Create", "Employee.View", "Employee.LinkUser",
                    "Attendance.CheckIn", "Attendance.View",
                    "Leave.Request", "Leave.Approve", "Leave.View",
                    "ESS.View", "ESS.CheckIn", "ESS.RequestLeave"
                ],
                cancellationToken);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString())
            };

            var token = IssueToken(configuration, claims);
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

            var token = IssueToken(configuration, claims);
            return Results.Ok(new { access_token = token });
        });

        app.MapGet("/api/dev/whoami", (ClaimsPrincipal user) =>
            Results.Ok(user.Claims.Select(c => new { c.Type, c.Value }))).RequireAuthorization();
    }

    private static string IssueToken(IConfiguration configuration, IEnumerable<Claim> claims)
    {
        var jwt = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
