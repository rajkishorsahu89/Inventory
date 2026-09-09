using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace ERP.Api;

// Development-only convenience: issues a JWT signed with the local dev key so the
// API can be exercised without a real Entra External ID tenant configured. Never
// exposed outside Development (see Program.cs).
public static class DevTokenEndpoint
{
    public static void MapDevTokenEndpoint(this WebApplication app)
    {
        app.MapPost("/api/dev/token", (IConfiguration configuration, Guid? tenantId) =>
        {
            var jwt = configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("tid", (tenantId ?? Guid.NewGuid()).ToString()),
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            return Results.Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token) });
        });
    }
}
