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

            var jwt = configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("tid", organisationId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            return Results.Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), tenantId = organisationId });
        });

        app.MapGet("/api/dev/whoami", (ClaimsPrincipal user) =>
            Results.Ok(user.Claims.Select(c => new { c.Type, c.Value }))).RequireAuthorization();
    }
}
