using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Api;

// Shared by /api/signup (real) and /api/dev/token, /api/dev/platform-staff-token
// (dev-only convenience) — all three issue against the same symmetric dev-signing
// key (§6.6). Swap for Authority-based validation against a real IdP in production
// without touching either caller.
internal static class JwtTokenIssuer
{
    public static string Issue(IConfiguration configuration, IEnumerable<Claim> claims)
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
